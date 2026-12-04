using System;
using System.Collections.Generic;
using System.Text;

namespace Shefaa.Core.Entities
{
    /// <summary>ENT-008 BannedSubstance: a banned active ingredient. Any medicine containing it is blocked (FR-012, D-03).</summary>
    public class BannedSubstance : IEntity
    {
        public int Id { get; set; }

        public int ActiveIngredientId { get; set; }

        public ActiveIngredient? ActiveIngredient { get; set; }
    }
}
