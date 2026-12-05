namespace StudentHub.Api.Models;

public sealed record Student(
    long Id,
    string FullName,
    string Email,
    string Specialty,
    short Course,
    DateTimeOffset CreatedAt);

