namespace YourAppNamespace.Models
{
    public class TicketModel
    {
        public int TicketId { get; set; }
        public string? TicketStatus { get; set; }
        public DateTime? TicketBookingTime { get; set; }
        public DateTime? TicketPurchaseTime { get; set; }
        public decimal? PricePaid { get; set; }
        public string? SeatNo { get; set; }
        public string? UserName { get; set; }
    }
}