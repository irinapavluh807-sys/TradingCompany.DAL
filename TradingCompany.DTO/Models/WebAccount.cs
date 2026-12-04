namespace TradingCompany.DTO.Models;
public sealed class WebAccount
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "Viewer";
    public int? ManagerId { get; set; }
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");
}
public sealed record AccountProfile(int Id, string Login, string FullName, string Email, string Role, int? ManagerId, string SecurityStamp);
