using System;
using System.Collections.Generic;
using System.Text;

namespace Shefaa.Core.Entities
{
    /// <summary>ENT-027 ActiveIngredient: master list shared by the catalog, the banned list and allergies (D-08).</summary>
    public class ActiveIngredient : IEntity
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
