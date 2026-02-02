using System;

namespace KeyPunchActivator.App.Models
{
    public record KeyDelivery(
        string Key,
        string DeliveryToken,
        DateTime? ExpiresAt,
        int CreditsRemaining);
}

