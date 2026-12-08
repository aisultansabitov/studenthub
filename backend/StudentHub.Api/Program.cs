using System.ComponentModel.DataAnnotations;
using Npgsql;
using StudentHub.Api.Models;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is missing.");

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins("http://localhost:4200", "http://127.0.0.1:4200")
          .AllowAnyHeader()
          .AllowAnyMethod()));

var app = builder.Build();
app.UseCors();

await InitializeDatabaseAsync(app.Services.GetRequiredService<NpgsqlDataSource>());

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/api/students", async (
    string? search,
    NpgsqlDataSource dataSource,
    CancellationToken cancellationToken) =>
{
    const string sql = """
        SELECT id, full_name, email, specialty, course, created_at
        FROM students
        WHERE full_name ILIKE @search
           OR email ILIKE @search
           OR specialty ILIKE @search
        ORDER BY created_at DESC, id DESC;
        """;

    await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
    await using var command = new NpgsqlCommand(sql, connection);
    command.Parameters.AddWithValue("search", string.IsNullOrWhiteSpace(search) ? "%" : $"%{search.Trim()}%");

    var students = new List<Student>();
    await using var reader = await command.ExecuteReaderAsync(cancellationToken);
    while (await reader.ReadAsync(cancellationToken))
    {
        students.Add(ReadStudent(reader));
    }

    return Results.Ok(students);
});

app.MapGet("/api/students/{id:long}", async (
    long id,
    NpgsqlDataSource dataSource,
    CancellationToken cancellationToken) =>
{
    const string sql = """
        SELECT id, full_name, email, specialty, course, created_at
        FROM students
        WHERE id = @id;
        """;

    await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
    await using var command = new NpgsqlCommand(sql, connection);
    command.Parameters.AddWithValue("id", id);
    await using var reader = await command.ExecuteReaderAsync(cancellationToken);

    IResult result = await reader.ReadAsync(cancellationToken)
        ? Results.Ok(ReadStudent(reader))
        : Results.NotFound(new { message = "Студент не найден." });
    return result;
});

app.MapPost("/api/students", async (
    StudentRequest request,
    NpgsqlDataSource dataSource,
    CancellationToken cancellationToken) =>
{
    var errors = Validate(request);
    if (errors.Count > 0)
    {
        return (IResult)Results.ValidationProblem(errors);
    }

    const string sql = """
        INSERT INTO students (full_name, email, specialty, course)
        VALUES (@fullName, @email, @specialty, @course)
        RETURNING id, full_name, email, specialty, course, created_at;
        """;

    try
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = CreateStudentCommand(sql, connection, request);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        var student = ReadStudent(reader);
        return (IResult)Results.Created($"/api/students/{student.Id}", student);
    }
    catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
    {
        return (IResult)Results.Conflict(new { message = "Студент с таким email уже существует." });
    }
});

app.MapPut("/api/students/{id:long}", async (
    long id,
    StudentRequest request,
    NpgsqlDataSource dataSource,
    CancellationToken cancellationToken) =>
{
    var errors = Validate(request);
    if (errors.Count > 0)
    {
        return (IResult)Results.ValidationProblem(errors);
    }

    const string sql = """
        UPDATE students
        SET full_name = @fullName,
            email = @email,
            specialty = @specialty,
            course = @course
        WHERE id = @id
        RETURNING id, full_name, email, specialty, course, created_at;
        """;

    try
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = CreateStudentCommand(sql, connection, request);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        IResult result = await reader.ReadAsync(cancellationToken)
            ? Results.Ok(ReadStudent(reader))
            : Results.NotFound(new { message = "Студент не найден." });
        return result;
    }
    catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
    {
        return (IResult)Results.Conflict(new { message = "Студент с таким email уже существует." });
    }
});

app.MapDelete("/api/students/{id:long}", async (
    long id,
    NpgsqlDataSource dataSource,
    CancellationToken cancellationToken) =>
{
    const string sql = "DELETE FROM students WHERE id = @id;";
    await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
    await using var command = new NpgsqlCommand(sql, connection);
    command.Parameters.AddWithValue("id", id);

    var deleted = await command.ExecuteNonQueryAsync(cancellationToken);
    return deleted == 0
        ? (IResult)Results.NotFound(new { message = "Студент не найден." })
        : Results.NoContent();
});

app.Run("http://0.0.0.0:5001");

static NpgsqlCommand CreateStudentCommand(string sql, NpgsqlConnection connection, StudentRequest request)
{
    var command = new NpgsqlCommand(sql, connection);
    command.Parameters.AddWithValue("fullName", request.FullName.Trim());
    command.Parameters.AddWithValue("email", request.Email.Trim().ToLowerInvariant());
    command.Parameters.AddWithValue("specialty", request.Specialty.Trim());
    command.Parameters.AddWithValue("course", request.Course);
    return command;
}

static Dictionary<string, string[]> Validate(StudentRequest request)
{
    var validationResults = new List<ValidationResult>();
    var context = new ValidationContext(request);
    Validator.TryValidateObject(request, context, validationResults, validateAllProperties: true);

    return validationResults
        .SelectMany(result => result.MemberNames.DefaultIfEmpty("request"), (result, member) => new
        {
            Member = member,
            Message = result.ErrorMessage ?? "Некорректное значение."
        })
        .GroupBy(result => result.Member)
        .ToDictionary(group => group.Key, group => group.Select(result => result.Message).ToArray());
}

static Student ReadStudent(NpgsqlDataReader reader) => new(
    reader.GetInt64(0),
    reader.GetString(1),
    reader.GetString(2),
    reader.GetString(3),
    reader.GetInt16(4),
    reader.GetFieldValue<DateTimeOffset>(5));

static async Task InitializeDatabaseAsync(NpgsqlDataSource dataSource)
{
    const string sql = """
        CREATE TABLE IF NOT EXISTS students (
            id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
            full_name VARCHAR(120) NOT NULL,
            email VARCHAR(254) NOT NULL UNIQUE,
            specialty VARCHAR(120) NOT NULL,
            course SMALLINT NOT NULL CHECK (course BETWEEN 1 AND 6),
            created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
        );

        INSERT INTO students (full_name, email, specialty, course)
        VALUES
            ('Алия Нурланова', 'aliya@example.com', 'Кибербезопасность', 2),
            ('Данияр Сейткали', 'daniyar@example.com', 'Информационные системы', 3),
            ('Мадина Ермекова', 'madina@example.com', 'Веб-разработка', 1)
        ON CONFLICT (email) DO NOTHING;
        """;

    await using var connection = await dataSource.OpenConnectionAsync();
    await using var command = new NpgsqlCommand(sql, connection);
    await command.ExecuteNonQueryAsync();
}

