using System;
using System.Collections.Generic;
using System.Text;

namespace Shefaa.Core.Entities
{
    /// <summary> ENT-025 Category: medicine category managed by admins (D-01, FR-046).</summary>
    public class Category : IEntity
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        /// <summary>Medicines in this category are prescription-only (FR-020).</summary>
        public bool RequiresPrescription { get; set; }

        public List<Medicine> Medicines { get; set; } = [];
    }
}
