namespace house_training_tracking.RequestObjects
{
    public class UpdateTraineeRequest
    {
        public int OriginalId { get; set; }
        public int NewId { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public bool IsEnrolled { get; set; }
        public string JobTitle { get; set; }
        public string Party { get; set; }
    }
}
