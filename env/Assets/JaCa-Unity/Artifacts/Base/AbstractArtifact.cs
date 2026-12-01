using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Data shared by every artifact of the scene: its type, the Is Grabbable flag and the
/// properties written in the .jcm file. The WebSocket server and the port come from AbstractMasElement.
/// </summary>
public class AbstractArtifact : AbstractMasElement
{
    // JSON of the <type>Properties field, written in the .jcm file as the third init argument.
    protected string artifactProperties;
    [SerializeField]
    protected ArtifactTypeEnum artifactType;

    // Names of the public fields of the artifact.
    [SerializeField] public bool isGrabbable;
    protected List<string> propertyNames = new List<string>();
    public string ArtifactProperties
    {
        get => artifactProperties;
        protected set => artifactProperties = value;
    }

    public ArtifactTypeEnum ArtifactType => artifactType;

    public List<string> PropertyNames => propertyNames;

    public string GetArtifactTypeName()
    {
        return artifactType.ToString();
    }
}
