using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Data.Contexts;

public sealed class HrAssistantDbContext(DbContextOptions<HrAssistantDbContext> options)
    : DbContext(options)
{
}
