using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Shopier
{
    public class SyncResultDto
    {
        public int TotalReceived { get; set; }

        public int Added { get; set; }

        public int Updated { get; set; }

        public int Unchanged { get; set; }

        public int Skipped { get; set; }

        public DateTimeOffset StartedAt { get; set; }

        public DateTimeOffset CompletedAt { get; set; }

        public double DurationMilliseconds =>
            (CompletedAt - StartedAt).TotalMilliseconds;
    }
}
