using Portfolio.Models;
using Npgsql;

namespace Portfolio.Data;

// Every SQL statement about projects lives in this one class,
// including the two methods that save a project and its images in ONE transaction.
public class ProjectRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ProjectRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    // The start of every SELECT: the project, its course, and its first image (the cover).
    private const string SelectProjects =
        "SELECT p.project_id, p.course_id, p.title, p.summary, p.video_url, p.difficulty, p.completed_on, " +
        "c.code, c.title, " +
        "(SELECT i.image_url FROM portfolio.project_image i WHERE i.project_id = p.project_id ORDER BY i.image_id LIMIT 1) " +
        "FROM portfolio.project p JOIN portfolio.course c ON c.course_id = p.course_id ";

    // Copies the current row into a Project. The positions 0 to 9 match SelectProjects.
    private static Project ReadProject(NpgsqlDataReader reader)
    {
        return new Project
        {
            ProjectId = reader.GetInt64(0),
            CourseId = reader.GetInt64(1),
            Title = reader.GetString(2),
            Summary = reader.IsDBNull(3) ? null : reader.GetString(3),
            VideoUrl = reader.IsDBNull(4) ? null : reader.GetString(4),
            Difficulty = reader.GetInt32(5),
            CompletedOn = reader.GetFieldValue<DateOnly>(6),
            CourseCode = reader.GetString(7),
            CourseTitle = reader.GetString(8),
            CoverUrl = reader.IsDBNull(9) ? null : reader.GetString(9)
        };
    }

    // READ: every project, newest first.
    public async Task<List<Project>> GetAllAsync()
    {
        var projects = new List<Project>();

        await using var command = _dataSource.CreateCommand(SelectProjects + "ORDER BY p.completed_on DESC;");
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            projects.Add(ReadProject(reader));
        }
        return projects;
    }

    // READ: the projects of one course.
    public async Task<List<Project>> GetByCourseAsync(long courseId)
    {
        var projects = new List<Project>();

        await using var command = _dataSource.CreateCommand(
            SelectProjects + "WHERE p.course_id = @course_id ORDER BY p.completed_on DESC;");
        command.Parameters.AddWithValue("course_id", courseId);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            projects.Add(ReadProject(reader));
        }
        return projects;
    }

    // READ: one project, or null when no project has that id.
    public async Task<Project?> GetByIdAsync(long id)
    {
        await using var command = _dataSource.CreateCommand(SelectProjects + "WHERE p.project_id = @id;");
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadProject(reader) : null;
    }

    // CREATE: save a project AND its images in one transaction.
    // If any statement fails, for example the same image URL twice, the transaction is rolled back,
    // nothing is saved, and the PostgresException goes on to the controller.
    public async Task AddWithImagesAsync(ProjectForm form, List<string> imageUrls)
    {
        // 1. Open one connection to the database.
        await using var connection = await _dataSource.OpenConnectionAsync();
        // 2. Start a transaction on that connection.
        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            // 3. Insert the project, and get back the id the database chose for it.
            long projectId;
            await using (var insert = new NpgsqlCommand(
                "INSERT INTO portfolio.project (course_id, title, summary, video_url, difficulty, completed_on) " +
                "VALUES (@course_id, @title, @summary, @video_url, @difficulty, @completed_on) " +
                "RETURNING project_id;",
                connection, transaction))
            {
                insert.Parameters.AddWithValue("course_id", form.CourseId!.Value);
                insert.Parameters.AddWithValue("title", form.Title);
                insert.Parameters.AddWithValue("summary", (object?)form.Summary ?? DBNull.Value);
                insert.Parameters.AddWithValue("video_url", (object?)form.VideoUrl ?? DBNull.Value);
                insert.Parameters.AddWithValue("difficulty", form.Difficulty);
                insert.Parameters.AddWithValue("completed_on", form.CompletedOn);
                projectId = Convert.ToInt64(await insert.ExecuteScalarAsync());
            }

            // 4. Insert every image, on the same connection and the same transaction.
            foreach (var url in imageUrls)
            {
                await InsertImageAsync(connection, transaction, projectId, url);
            }

            // 5. Everything worked: make it permanent.
            await transaction.CommitAsync();
        }
        catch
        {
            // Something failed: undo everything, then tell the controller.
            await transaction.RollbackAsync();
            throw;
        }
    }

    // UPDATE: change a project and replace its whole image list, in one transaction.
    // Returns false when the project no longer exists.
    public async Task<bool> UpdateWithImagesAsync(ProjectForm form, List<string> imageUrls)
    {
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            // 1. Change the project's own columns.
            int changed;
            await using (var update = new NpgsqlCommand(
                "UPDATE portfolio.project " +
                "SET course_id = @course_id, title = @title, summary = @summary, video_url = @video_url, " +
                "difficulty = @difficulty, completed_on = @completed_on " +
                "WHERE project_id = @project_id;",
                connection, transaction))
            {
                update.Parameters.AddWithValue("course_id", form.CourseId!.Value);
                update.Parameters.AddWithValue("title", form.Title);
                update.Parameters.AddWithValue("summary", (object?)form.Summary ?? DBNull.Value);
                update.Parameters.AddWithValue("video_url", (object?)form.VideoUrl ?? DBNull.Value);
                update.Parameters.AddWithValue("difficulty", form.Difficulty);
                update.Parameters.AddWithValue("completed_on", form.CompletedOn);
                update.Parameters.AddWithValue("project_id", form.ProjectId);
                changed = await update.ExecuteNonQueryAsync();
            }
            if (changed == 0)
            {
                await transaction.RollbackAsync();
                return false;
            }

            // 2. Remove the old images.
            await using (var delete = new NpgsqlCommand(
                "DELETE FROM portfolio.project_image WHERE project_id = @project_id;",
                connection, transaction))
            {
                delete.Parameters.AddWithValue("project_id", form.ProjectId);
                await delete.ExecuteNonQueryAsync();
            }

            // 3. Insert the new list. A repeated URL throws here, and the rollback brings the old images back.
            foreach (var url in imageUrls)
            {
                await InsertImageAsync(connection, transaction, form.ProjectId, url);
            }

            // 4. Everything worked: make it permanent.
            await transaction.CommitAsync();
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // DELETE: remove one project. Its images are deleted with it (ON DELETE CASCADE).
    public async Task DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.project WHERE project_id = @id;";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        await command.ExecuteNonQueryAsync();
    }

    // Inserts one image on a connection and transaction that are already open.
    private static async Task InsertImageAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, long projectId, string url)
    {
        await using var insert = new NpgsqlCommand(
            "INSERT INTO portfolio.project_image (project_id, image_url) VALUES (@project_id, @image_url);",
            connection, transaction);
        insert.Parameters.AddWithValue("project_id", projectId);
        insert.Parameters.AddWithValue("image_url", url);
        await insert.ExecuteNonQueryAsync();
    }
}