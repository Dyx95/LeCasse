using System;

/// <summary>
/// Modèle de données pour Assets/Data/banque_unity_spec.json (plan de l'agence bancaire),
/// désérialisé via JsonUtility par GameSceneBuilder. Schéma volontairement figé sur ce fichier :
/// pas de champ non utilisé par la génération (conventions/materials/readme ignorés, codés en dur
/// dans GameSceneBuilder puisqu'ils ne varient pas).
/// </summary>
[Serializable]
public class BankRoom
{
    public string id, name, kind, material;
    public float x, z, width, depth, wallThickness;
}

[Serializable]
public class BankDoor
{
    public string id, type, axis, swing, hinge;
    public float[] center;
    public float width, height, thickness;
    public string[] connects;
    public bool locked;
}

[Serializable]
public class BankWindow
{
    public string id, type, axis;
    public float[] center;
    public float width, height, sill;
    public string[] between;
}

[Serializable]
public class BankFurniture
{
    public string id, type, room, material;
    public float[] center;
    public float[] size;   // [largeur x, profondeur z] — absent (null) pour les chaises
    public float radius;   // >0 pour les chaises (cylindre)
    public float height;
}

[Serializable]
public class BankStairs
{
    public string id, room, direction_down, direction_up, from_level, to_level, note;
    public float width;
}

[Serializable]
public class BankElevator
{
    public string id, room;
    public string[] serves;
}

[Serializable]
public class BankCamera
{
    public string id, type;
    public float[] center;
    public float height;
}

[Serializable]
public class BankLevel
{
    public string id, name;
    public float floorY, ceilingHeight, floorThickness;
    public BankRoom[] rooms;
    public BankDoor[] doors;
    public BankWindow[] windows;
    public BankFurniture[] furniture;
    public BankStairs[] stairs;
    public BankElevator[] elevators;
    public BankCamera[] cameras;

    public BankRoom FindRoom(string roomId)
    {
        if (rooms == null) return null;
        foreach (var r in rooms) if (r.id == roomId) return r;
        return null;
    }
}

[Serializable]
public class BankFootprint
{
    public float x, z, width, depth;
}

[Serializable]
public class BankSpec
{
    public string format, name;
    public BankFootprint footprint;
    public BankLevel[] levels;

    public BankLevel FindLevel(string levelId)
    {
        if (levels == null) return null;
        foreach (var l in levels) if (l.id == levelId) return l;
        return null;
    }
}
