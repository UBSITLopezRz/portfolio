-- schema.sql : the Portfolio database
-- Run this first, once. It removes any existing portfolio schema and rebuilds it empty.
DROP SCHEMA IF EXISTS portfolio CASCADE;
CREATE SCHEMA portfolio;

CREATE TABLE portfolio.course (
    course_id   BIGINT GENERATED ALWAYS AS IDENTITY,
    code        VARCHAR(10)  NOT NULL,
    title       VARCHAR(100) NOT NULL,
    description VARCHAR(300),
    units       INTEGER      NOT NULL DEFAULT 3,
    CONSTRAINT pk_course       PRIMARY KEY (course_id),
    CONSTRAINT uq_course_code  UNIQUE (code),
    CONSTRAINT chk_course_units CHECK (units BETWEEN 1 AND 6)
);

CREATE TABLE portfolio.project (
    project_id   BIGINT GENERATED ALWAYS AS IDENTITY,
    course_id    BIGINT       NOT NULL,
    title        VARCHAR(100) NOT NULL,
    summary      VARCHAR(500),
    video_url    VARCHAR(200),
    difficulty   INTEGER      NOT NULL DEFAULT 3,
    completed_on DATE         NOT NULL DEFAULT CURRENT_DATE,
    CONSTRAINT pk_project              PRIMARY KEY (project_id),
    CONSTRAINT fk_project_course       FOREIGN KEY (course_id) REFERENCES portfolio.course (course_id) ON DELETE RESTRICT,
    CONSTRAINT uq_project_course_title UNIQUE (course_id, title),
    CONSTRAINT chk_project_difficulty  CHECK (difficulty BETWEEN 1 AND 5)
);

CREATE TABLE portfolio.project_image (
    image_id   BIGINT GENERATED ALWAYS AS IDENTITY,
    project_id BIGINT       NOT NULL,
    image_url  VARCHAR(500) NOT NULL,
    CONSTRAINT pk_project_image     PRIMARY KEY (image_id),
    CONSTRAINT fk_image_project     FOREIGN KEY (project_id) REFERENCES portfolio.project (project_id) ON DELETE CASCADE,
    CONSTRAINT uq_image_project_url UNIQUE (project_id, image_url)
);