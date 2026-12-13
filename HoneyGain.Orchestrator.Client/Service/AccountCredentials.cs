namespace HoneyGain.Orchestrator.Client.Service
{
    /// <summary>
    /// Contains credentials assigned to a device by the orchestrator.
    /// </summary>
    public sealed class AccountCredentials(string emailAddress, string password)
    {
        /// <summary>
        /// Gets the account e-mail address.
        /// </summary>
        public string EmailAddress { get; } = emailAddress;

        /// <summary>
        /// Gets the account password.
        /// </summary>
        public string Password { get; } = password;
    }
}
