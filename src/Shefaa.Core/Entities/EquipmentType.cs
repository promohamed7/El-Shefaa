using System;
using System.Collections.Generic;
using System.Text;

namespace Shefaa.Core.Entities
{
    /// <summary>ENT-009 EquipmentType: e.g. wheelchair, crutches, nebulizer (FR-010).</summary>
    public class EquipmentType : IEntity
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
