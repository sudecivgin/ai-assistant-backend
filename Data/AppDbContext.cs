using AiAssistantApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AiAssistantApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Flashcard> Flashcards => Set<Flashcard>();
    public DbSet<PdfSummary> PdfSummaries => Set<PdfSummary>();
    public DbSet<QuizResult> QuizResults => Set<QuizResult>();
    public DbSet<ChatConversation> ChatConversations => Set<ChatConversation>();
    public DbSet<ChatEntry> ChatEntries => Set<ChatEntry>();
}
