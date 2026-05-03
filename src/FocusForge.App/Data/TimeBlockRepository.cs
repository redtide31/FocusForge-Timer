#nullable enable

using FocusForge.App.Models;
using Microsoft.EntityFrameworkCore;

namespace FocusForge.App.Data;

public class TimeBlockRepository
{
    private readonly FocusForgeDbContext _db;

    public TimeBlockRepository(FocusForgeDbContext db)
    {
        _db = db;
    }

    public List<TimeBlock> GetBlocksForDate(DateOnly date)
    {
        return _db.TimeBlocks
            .Where(b => b.Date == date)
            .AsEnumerable()
            .OrderBy(b => b.StartTime)
            .ToList();
    }

    public void AddBlock(TimeBlock block)
    {
        _db.TimeBlocks.Add(block);
        _db.SaveChanges();
    }

    public void UpdateBlock(TimeBlock block)
    {
        var existing = _db.TimeBlocks.Find(block.Id);
        if (existing is not null)
        {
            _db.Entry(existing).CurrentValues.SetValues(block);
            _db.SaveChanges();
        }
    }

    public void DeleteBlock(int id)
    {
        var block = _db.TimeBlocks.Find(id);
        if (block is not null)
        {
            _db.TimeBlocks.Remove(block);
            _db.SaveChanges();
        }
    }

    /// <summary>
    /// Returns any existing time blocks that overlap with the given block
    /// (same date, overlapping time ranges). Excludes the block itself if it
    /// has already been saved (Id > 0).
    /// </summary>
    public List<TimeBlock> CheckOverlaps(TimeBlock block)
    {
        var query = _db.TimeBlocks
            .Where(b => b.Date == block.Date)
            .AsEnumerable()
            .Where(b => b.StartTime < block.EndTime && b.EndTime > block.StartTime);

        if (block.Id > 0)
        {
            query = query.Where(b => b.Id != block.Id);
        }

        return query.OrderBy(b => b.StartTime).ToList();
    }
}
