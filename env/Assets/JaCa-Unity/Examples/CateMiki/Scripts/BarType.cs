using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Artifact type of a shop of the CateMiki example: Bar.
/// </summary>
public class BarType : GenericArtifactType
{
    // ArtifactTypeEnum.Bar.
    public override ArtifactTypeEnum GetShopType()
    {
        return ArtifactTypeEnum.Bar;
    }
}
