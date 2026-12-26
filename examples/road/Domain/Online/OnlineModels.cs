using System;
using System.Collections.Generic;

namespace Example.Domain.Online
{
    public sealed class OnlineAccount
    {
        public OnlineAccount(string id, string name)
        {
            Id = id;
            Name = name;
        }

        public string Id { get; }
        public string Name { get; }
    }

    /// <summary>One row of the board that all players share.</summary>
    public sealed class OnlineTime
    {
        public OnlineTime(int rank, string name, float seconds, int stars, bool isMe)
        {
            Rank = rank;
            Name = name;
            Seconds = seconds;
            Stars = stars;
            IsMe = isMe;
        }

        public int Rank { get; }
        public string Name { get; }
        public float Seconds { get; }
        public int Stars { get; }
        public bool IsMe { get; }
    }

    public sealed class OnlineBoard
    {
        public OnlineBoard(IReadOnlyList<OnlineTime> items, OnlineTime me)
        {
            Items = items;
            Me = me;
        }

        public IReadOnlyList<OnlineTime> Items { get; }

        /// <summary>The player's own row, which may be below the ones listed. Null without one.</summary>
        public OnlineTime Me { get; }
    }

    /// <summary>News written in the game panel.</summary>
    public sealed class Announcement
    {
        public Announcement(string id, string title, string body)
        {
            Id = id;
            Title = title;
            Body = body;
        }

        public string Id { get; }
        public string Title { get; }
        public string Body { get; }
    }

    /// <summary>A call to the server that did not work. The message is for the log, not the player.</summary>
    public sealed class OnlineException : Exception
    {
        /// <param name="status">The HTTP status, or 0 when the server was not reached.</param>
        public OnlineException(long status, string message) : base(message) => Status = status;

        public long Status { get; }
    }
}
