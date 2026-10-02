using System;

/// <summary>
/// Modèle de données pour Assets/Data/camionnette_unity_spec.json, désérialisé via JsonUtility
/// par GameSceneBuilder. `body_profile_side` est stocké en liste d'objets {z,y} dans le fichier
/// projet (plutôt que les tableaux de tableaux du document d'origine) car JsonUtility ne sait pas
/// désérialiser un tableau de tableaux.
/// </summary>
[Serializable]
public class ProfilePoint
{
    public float z, y;
}

[Serializable]
public class VehiclePart
{
    public string id, type, material, tag;
    public float[] center;
    public float[] size;
    public float[] rotation; // optionnel ; absent (null) => pas de rotation
}

[Serializable]
public class VehicleDoor
{
    public string id, type;
    public float[] hinge;
    public float width, height;
}

[Serializable]
public class VehicleWindow
{
    public string id, type;
    public float[] center;
    public float[] size;
    public float[] rotation;
}

[Serializable]
public class VehicleLight
{
    public string id, color;
    public float[] center;
}

[Serializable]
public class VehicleDimensions
{
    public float length, width, height, heightWithAntenna, wheelbase, groundClearance, massKg;
}

[Serializable]
public class VehicleSpec
{
    public string format, name;
    public VehicleDimensions dimensions;
    public ProfilePoint[] body_profile_side;
    public VehiclePart[] parts;
    public VehicleDoor[] doors;
    public VehicleWindow[] windows;
    public VehicleLight[] lights;

    public VehiclePart FindPart(string id)
    {
        if (parts == null) return null;
        foreach (var p in parts) if (p.id == id) return p;
        return null;
    }
}
