using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Type marker for the objects that the explorer finds in the rooms (artifact type RoomObject).
/// </summary>
public class RoomObjectType : GenericArtifactType
{
    public override ArtifactTypeEnum GetShopType()
    {
        return ArtifactTypeEnum.RoomObject;
    }
}
