namespace Mayhem;

using System.Collections.Generic;
using PlayerRoles;

public class Config
{
    public bool Debug { get; set; }
#if DEBUG
        = true;
#else
        = false;
#endif

    public bool LimitScpSpawnsToOne { get; set; } = true;
    public bool ForceScp173Spawn { get; set; } = true;
    public List<RoleTypeId> DisabledScps { get; set; } = new()
    {
        RoleTypeId.Scp106,
        RoleTypeId.Scp049,
        RoleTypeId.Scp079,
        RoleTypeId.Scp096,
        RoleTypeId.Scp0492,
        RoleTypeId.Scp939,
        RoleTypeId.Scp3114
    };
}
