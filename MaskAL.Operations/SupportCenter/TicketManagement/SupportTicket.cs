namespace MaskAL.Operations.SupportCenter.TicketManagement;
public class SupportTicket {
    public int TicketId { get; set; }
    public string UserRole { get; set; } = "Trader"; // Trader, Admin, Auditor
    public string Description { get; set; } = string.Empty;
}
