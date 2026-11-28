using System;
using System.Collections.Generic;
using System.Text;

namespace Shefaa.Core.Entities
{
    /// <summary>ENT-028 MedicineIngredient: one active ingredient of a medicine with its strength (D-08, FR-019).</summary>
    public class MedicineIngredient : IEntity
    {
        public int Id { get; set; }

        public int MedicineId { get; set; }

        public Medicine? Medicine { get; set; }

        public int ActiveIngredientId { get; set; }

        public ActiveIngredient? ActiveIngredient { get; set; }

        /// <summary>Strength of this ingredient, e.g. "500 mg". Keep one format so alternatives can be compared (FR-019).</summary>
        public string Strength { get; set; } = string.Empty;
    }
}
