namespace house_training_tracking.RequestObjects
{
    // This model has been created to help with the email fuctionality
    public class EmailRequest
    {
        public List<string> Recipients { get; set; }
        public string Subject { get; set; }
        public string Body { get; set; }
        public bool IsAdmin { get; set; }
    }
}
