-- seed.sql : sample data for the Portfolio
-- Run this after schema.sql. Replace the sample rows with your own through the editor pages.
INSERT INTO portfolio.course (code, title, description, units) VALUES
('DBMWEB1', 'Database Management and Web Systems', 'Relational design, SQL, and data-driven web applications with ASP.NET Core MVC and PostgreSQL.', 3),
('PROG1',   'Computer Programming 1', 'First steps in programming: variables, control flow, functions and problem solving.', 3),
('WEBDEV1', 'Web Development Fundamentals', 'HTML, CSS and JavaScript for building responsive websites.', 3);

INSERT INTO portfolio.project (course_id, title, summary, video_url, difficulty, completed_on) VALUES
((SELECT course_id FROM portfolio.course WHERE code = 'DBMWEB1'), 'Library System 1',
 'A library web app that connects ASP.NET Core MVC to Supabase PostgreSQL, with list, add, edit and delete pages for books and members.',
 'https://www.youtube.com/watch?v=jNQXAC9IVRw', 3, '2026-10-12'),
((SELECT course_id FROM portfolio.course WHERE code = 'DBMWEB1'), 'Library System 2',
 'Adds error messages for database refusals, validation with regular expressions, and borrowing a book inside a transaction.',
 NULL, 4, '2026-11-16'),
((SELECT course_id FROM portfolio.course WHERE code = 'PROG1'), 'Number Guessing Game',
 'A console game that picks a secret number and gives higher or lower hints.',
 NULL, 1, '2025-10-20'),
((SELECT course_id FROM portfolio.course WHERE code = 'WEBDEV1'), 'Personal Landing Page',
 'A one-page website with a hero section, an about section and a contact form.',
 NULL, 2, '2026-03-10');

INSERT INTO portfolio.project_image (project_id, image_url) VALUES
((SELECT project_id FROM portfolio.project WHERE title = 'Library System 1'), 'https://picsum.photos/seed/library1a/960/540.jpg'),
((SELECT project_id FROM portfolio.project WHERE title = 'Library System 1'), 'https://picsum.photos/seed/library1b/960/540.jpg'),
((SELECT project_id FROM portfolio.project WHERE title = 'Library System 2'), 'https://picsum.photos/seed/library2a/960/540.jpg'),
((SELECT project_id FROM portfolio.project WHERE title = 'Library System 2'), 'https://picsum.photos/seed/library2b/960/540.jpg'),
((SELECT project_id FROM portfolio.project WHERE title = 'Number Guessing Game'), 'https://picsum.photos/seed/guessgame/960/540.jpg'),
((SELECT project_id FROM portfolio.project WHERE title = 'Personal Landing Page'), 'https://picsum.photos/seed/landing1/960/540.jpg');

-- Confirm: 3 courses, 4 projects, 6 images
SELECT (SELECT COUNT(*) FROM portfolio.course)        AS courses,
       (SELECT COUNT(*) FROM portfolio.project)       AS projects,
       (SELECT COUNT(*) FROM portfolio.project_image) AS images;