using Microsoft.EntityFrameworkCore;
using PipelineAPI.Data;
using PipelineAPI.Data.Entities;
using PipelineAPI.Repositories.Interfaces;

namespace PipelineAPI.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;
    public UserRepository(AppDbContext db) => _db = db;

    public Task<User?> GetByEmailAsync(string email) =>
        _db.Users.FirstOrDefaultAsync(u => u.Email == email);

    public Task<bool> EmailExistsAsync(string email) =>
        _db.Users.AnyAsync(u => u.Email == email);

    public async Task<User> AddAsync(User user)
    {
        await _db.Users.AddAsync(user);
        return user;
    }

    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}
