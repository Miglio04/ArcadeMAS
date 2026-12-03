using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Name and type of an artifact seen by an agent (sent in the sight message).
/// </summary>
public class ArtifactInfo
{
    private string artifactName;
    private string artifactType;    

    public string ArtifactName
    {
        get { return this.artifactName; }
        set { this.artifactName = value; }
    }

    public string ArtifactType
    {
        get { return this.artifactType; }
        set { this.artifactType = value; }
    }
}
