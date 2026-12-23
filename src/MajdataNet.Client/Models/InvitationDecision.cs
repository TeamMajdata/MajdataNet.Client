using MajdataNet.Client.Internal;
using System;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Supplies the private ticket and an explicit decision from the recipient.</summary>
    public sealed class InvitationDecision
    {
        /// <summary>Gets the ticket supplied in the email link fragment.</summary>
        public string Ticket { get; }

        /// <summary>Gets whether the recipient accepts the invitation.</summary>
        public bool Accept { get; }

        /// <summary>Creates a recipient decision.</summary>
        /// <param name="ticket">The unescaped ticket from the link fragment.</param>
        /// <param name="accept">True to accept, false to reject.</param>
        /// <exception cref="ArgumentException">The ticket is blank or exceeds 2048 characters.</exception>
        public InvitationDecision(string ticket, bool accept)
        {
            Ticket = ApiInput.Text(ticket, nameof(ticket));
            if (ticket.Length > 2048)
            {
                throw new ArgumentOutOfRangeException(nameof(ticket));
            }
            Accept = accept;
        }
    }
}
