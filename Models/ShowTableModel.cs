namespace YourAppNamespace.Models
{
    public class ShowTableModel
    {
        public int ShowId { get; set; }
        public DateTime? ShowTiming { get; set; }
        public int? ShowDuration { get; set; }
        public int HallId { get; set; }
        public int MovieId { get; set; }
        public DateTime? ShowDate { get; set; }
    }
}