using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Artifact type of a shop of the CateMiki example: FruitShop.
/// </summary>
public class FruitShopType : GenericArtifactType
{
    // ArtifactTypeEnum.FruitShop.
    public override ArtifactTypeEnum GetShopType()
    {
        return ArtifactTypeEnum.FruitShop;
    }
}
