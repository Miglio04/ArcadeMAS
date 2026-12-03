using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Artifact type of a shop of the CateMiki example: DressShop.
/// </summary>
public class DressShopType : GenericArtifactType
{
    // ArtifactTypeEnum.DressShop.
    public override ArtifactTypeEnum GetShopType()
    {
        return ArtifactTypeEnum.DressShop;
    }
}
