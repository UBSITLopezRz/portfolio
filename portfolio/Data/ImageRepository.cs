using Portfolio.Models;
using Npgsql;

namespace Portfolio.Data;

// Every SQL statement about single images lives in this one class.
// (Saving a project together with its images is in ProjectRepository: it is one transaction.)
public class ImageRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ImageRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    // Copies the current row into a ProjectImage. Positions 0 to 2 match the SELECTs below.
    private static ProjectImage ReadImage(NpgsqlDataReader reader)
    {
        return new ProjectImage
        {
            ImageId = reader.GetInt64(0),
            ProjectId = reader.GetInt64(1),
            ImageUrl = reader.GetString(2)
        };
    }

    // READ: the images of one project, in the order they were added.
    public async Task<List<ProjectImage>> GetByProjectAsync(long projectId)
    {
        const string sql = "SELECT image_id, project_id, image_url FROM portfolio.project_image " +
                           "WHERE project_id = @project_id ORDER BY image_id;";
        var images = new List<ProjectImage>();

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("project_id", projectId);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            images.Add(ReadImage(reader));
        }
        return images;
    }

    // READ: one image, or null when no image has that id.
    public async Task<ProjectImage?> GetByIdAsync(long id)
    {
        const string sql = "SELECT image_id, project_id, image_url FROM portfolio.project_image WHERE image_id = @id;";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadImage(reader) : null;
    }

    // CREATE: add one image to a project. The same URL twice for one project throws (23505).
    public async Task AddAsync(ProjectImage image)
    {
        const string sql = "INSERT INTO portfolio.project_image (project_id, image_url) VALUES (@project_id, @image_url);";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("project_id", image.ProjectId);
        command.Parameters.AddWithValue("image_url", image.ImageUrl);
        await command.ExecuteNonQueryAsync();
    }

    // UPDATE: change the URL of one image.
    public async Task UpdateAsync(ProjectImage image)
    {
        const string sql = "UPDATE portfolio.project_image SET image_url = @image_url WHERE image_id = @id;";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("image_url", image.ImageUrl);
        command.Parameters.AddWithValue("id", image.ImageId);
        await command.ExecuteNonQueryAsync();
    }

    // DELETE: remove one image.
    public async Task DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.project_image WHERE image_id = @id;";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        await command.ExecuteNonQueryAsync();
    }
}