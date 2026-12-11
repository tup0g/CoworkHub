using CoworkHub.Core.Abstractions;
using CoworkHub.Core.Exceptions;
using CoworkHub.Core.Models;

namespace CoworkHub.Core.Services;

/// <summary>Керування учасниками. Фіча 8: унікальний email (без урахування регістру), захист від видалення.</summary>
public class MemberService
{
    private readonly IMemberRepository _members;
    private readonly IBookingRepository _bookings;
    private readonly IClock _clock;

    public MemberService(IMemberRepository members, IBookingRepository bookings, IClock clock)
    {
        _members = members;
        _bookings = bookings;
        _clock = clock;
    }

    public Task<List<Member>> GetAllAsync() => _members.GetAllAsync();

    public Task<Member?> GetAsync(int id) => _members.GetByIdAsync(id);

    public async Task<Member> CreateAsync(Member member)
    {
        member.FullName = member.FullName.Trim();
        member.Email = NormalizeEmail(member.Email);
        if (await _members.GetByEmailAsync(member.Email) is not null)
            throw new BusinessRuleException(nameof(Member.Email), "Учасник з таким email вже зареєстрований");
        await _members.AddAsync(member);
        return member;
    }

    public async Task<Member> UpdateAsync(Member changes)
    {
        var member = await _members.GetByIdAsync(changes.Id) ?? throw new EntityNotFoundException("Учасник", changes.Id);
        var email = NormalizeEmail(changes.Email);
        var owner = await _members.GetByEmailAsync(email);
        if (owner is not null && owner.Id != member.Id)
            throw new BusinessRuleException(nameof(Member.Email), "Учасник з таким email вже зареєстрований");

        member.FullName = changes.FullName.Trim();
        member.Email = email;
        member.Tier = changes.Tier;
        await _members.UpdateAsync(member);
        return member;
    }

    public async Task DeleteAsync(int id)
    {
        var member = await _members.GetByIdAsync(id) ?? throw new EntityNotFoundException("Учасник", id);
        if (await _bookings.HasActiveUpcomingForMemberAsync(id, _clock.Now))
            throw new BusinessRuleException(string.Empty,
                $"Не можна видалити учасника «{member.FullName}»: у нього є майбутні активні бронювання");
        await _members.DeleteAsync(member);
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
