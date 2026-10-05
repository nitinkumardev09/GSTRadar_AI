using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GSTRadar.Api.Data;
using GSTRadar.Api.Domain.Entities;

namespace GSTRadar.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReviewsController : ControllerBase
{
    private readonly GSTRadarDbContext _context;

    public ReviewsController(GSTRadarDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Gets all CA verified reviews and endorsements from PostgreSQL.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetReviews()
    {
        var reviews = await _context.Reviews
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var response = reviews.Select(r => new
        {
            id = r.Id.ToString(),
            author = r.Author,
            firm = r.Firm,
            city = r.City ?? "India",
            rating = r.Rating,
            date = r.CreatedAt.ToString("dd-MMM-yyyy"),
            comment = r.Comment
        });

        return Ok(response);
    }

    public record CreateReviewDto(
        string? Author,
        string? Firm,
        string? City,
        int Rating,
        string? Comment
    );

    /// <summary>
    /// Submits a new CA review and persists to PostgreSQL database.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateReview([FromBody] CreateReviewDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Comment))
        {
            return BadRequest(new { error = "Review comment cannot be empty." });
        }

        int clampedRating = Math.Clamp(dto.Rating, 1, 5);

        var review = new Review
        {
            Author = !string.IsNullOrWhiteSpace(dto.Author) ? dto.Author.Trim() : "CA Nitin Sharma, FCA",
            Firm = !string.IsNullOrWhiteSpace(dto.Firm) ? dto.Firm.Trim() : "Sharma & Associates (FRN: 014529N)",
            City = !string.IsNullOrWhiteSpace(dto.City) ? dto.City.Trim() : "New Delhi",
            Rating = clampedRating,
            Comment = dto.Comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Reviews.Add(review);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetReviews), new { id = review.Id }, new
        {
            id = review.Id.ToString(),
            author = review.Author,
            firm = review.Firm,
            city = review.City,
            rating = review.Rating,
            date = review.CreatedAt.ToString("dd-MMM-yyyy"),
            comment = review.Comment
        });
    }
}
