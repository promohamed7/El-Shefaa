using System;
using System.Collections.Generic;
using System.Text;

namespace Shefaa.Core.Entities
{
    /// <summary>ENT-007 Medicine: a catalog medicine (FR-017).</summary>
    public class Medicine : IEntity
    {
        public int Id { get; set; }

        public string BrandName { get; set; } = string.Empty;

        public int CategoryId { get; set; }

        public Category? Category { get; set; }

        /// <summary>Needs cold chain, so it can only be handed over through a partner pharmacy (FR-013).</summary>
        public bool IsColdChain { get; set; }

        /// <summary>A medicine has at least one ingredient (D-08).</summary>
        public List<MedicineIngredient> Ingredients { get; set; } = [];
    }
}
