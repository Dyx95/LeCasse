using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

/// <summary>
/// Client du serveur de données du Casse (dossier Serveur/ du projet, Node.js).
///
/// Au lancement de l'application, télécharge la config des parties (niveau de difficulté actif, chrono, pénalité,
/// durée de la coupure, messages affichés). Sans réseau, on retombe sur la dernière config reçue (copie sur
/// l'appareil), puis sur les valeurs par défaut : le jeu reste jouable même si le serveur est éteint.
/// À la fin d'une partie, le master envoie le résultat ; le serveur répond avec les badges débloqués.
///
/// L'adresse du serveur est dans Assets/Resources/serveur_url.txt (modifiable sans toucher au code).
/// Créé automatiquement au démarrage, aucun objet à placer dans les scènes.
/// </summary>
public class ServeurCasse : MonoBehaviour
{
    // ---- Données échangées (mêmes noms de champs que le JSON du serveur, lus par JsonUtility) ----

    [Serializable]
    public class Niveau
    {
        public string id = "normal";
        public string nom = "Normal";
        public int chronoSec = 900;
        public int penaliteSec = 20;
        public int coupureSec = 12;
    }

    [Serializable]
    public class Messages
    {
        public string bureau = "Bureau du directeur déverrouillé !";
        public string electricite = "Électricité coupée : caméras et sécurité hors service !";
        public string alarme = "Alarme désactivée !";
        public string coffre = "Le coffre s'ouvre !";
        public string diamant = "Diamant récupéré ! Sortez de la banque !";
    }

    [Serializable]
    public class Config
    {
        public int version;
        public Niveau niveau = new Niveau();
        public Messages messages = new Messages();
    }

    [Serializable]
    public class Partie
    {
        public string resultat;      // "victoire" ou "defaite"
        public string difficulte;
        public int tempsRestantSec;
        public int dureeSec;
        public int erreurs;
        public int etapes;
        public bool reseau;
    }

    [Serializable] class Badge { public string id; public string nom; }
    [Serializable] class ReponsePartie { public Badge[] badges; }

    public enum Origine { Defaut, CopieLocale, Serveur }

    // ---- État ----

    /// <summary>Config utilisée pour la prochaine partie. Jamais nulle.</summary>
    public static Config Actuelle { get; private set; } = new Config();
    public static Origine Provenance { get; private set; } = Origine.Defaut;
    public static string Url { get; private set; } = DefaultUrl;

    const string DefaultUrl = "http://127.0.0.1:3000";
    const int TimeoutSec = 5;
    static string CachePath => Path.Combine(Application.persistentDataPath, "config_serveur.json");
    static ServeurCasse instance;
    static bool lobbyHook;

    // Exécuté à chaque lancement (et à chaque Play dans l'éditeur, même sans rechargement de domaine).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        var urlAsset = Resources.Load<TextAsset>("serveur_url");
        Url = urlAsset != null && !string.IsNullOrWhiteSpace(urlAsset.text) ? urlAsset.text.Trim().TrimEnd('/') : DefaultUrl;

        Actuelle = new Config();
        Provenance = Origine.Defaut;
        var cached = ReadCache();
        if (cached != null) { Actuelle = cached; Provenance = Origine.CopieLocale; }

        if (instance == null)
        {
            var go = new GameObject("ServeurCasse");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ServeurCasse>();
        }
        instance.StartCoroutine(instance.LoadConfig());

        // Retélécharger à chaque retour au lobby : un niveau changé sur la page d'admin s'applique à la partie
        // suivante sans relancer le jeu (la partie en cours garde sa config, figée par PuzzleManager).
        // Abonnement unique : sans rechargement de domaine, il survit d'un Play à l'autre dans l'éditeur.
        if (!lobbyHook)
        {
            lobbyHook = true;
            SceneManager.sceneLoaded += (scene, _) =>
            {
                if (scene.name == "Lobby" && instance != null && Time.frameCount > 1) instance.StartCoroutine(instance.LoadConfig());
            };
        }
    }

    IEnumerator LoadConfig()
    {
        using var req = UnityWebRequest.Get(Url + "/api/config");
        req.timeout = TimeoutSec;
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning($"[ServeurCasse] Serveur injoignable ({req.error}) : config {Provenance}.");
            yield break;
        }

        var config = Parse(req.downloadHandler.text);
        if (config == null)
        {
            Debug.LogWarning("[ServeurCasse] Config reçue invalide, ignorée.");
            yield break;
        }
        Actuelle = config;
        Provenance = Origine.Serveur;
        try { File.WriteAllText(CachePath, req.downloadHandler.text); }
        catch (Exception e) { Debug.LogWarning($"[ServeurCasse] Copie locale impossible : {e.Message}"); }
        Debug.Log($"[ServeurCasse] Config v{config.version} reçue : niveau {config.niveau.nom}, {config.niveau.chronoSec} s.");
    }

    /// <summary>
    /// Envoie le résultat de la partie. <paramref name="done"/> reçoit le texte à afficher sur l'écran de fin
    /// (badges débloqués, ou « non enregistré » si le serveur ne répond pas).
    /// </summary>
    public static void SendResult(Partie partie, Action<string> done)
    {
        if (instance == null) { done("Résultat non enregistré."); return; }
        instance.StartCoroutine(instance.PostResult(partie, done));
    }

    IEnumerator PostResult(Partie partie, Action<string> done)
    {
        using var req = new UnityWebRequest(Url + "/api/parties", "POST")
        {
            uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(partie))),
            downloadHandler = new DownloadHandlerBuffer(),
            timeout = TimeoutSec,
        };
        req.SetRequestHeader("Content-Type", "application/json");
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning($"[ServeurCasse] Résultat non envoyé : {req.error} {req.downloadHandler.text}");
            done("Serveur injoignable : résultat non enregistré.");
            yield break;
        }

        ReponsePartie rep = null;
        try { rep = JsonUtility.FromJson<ReponsePartie>(req.downloadHandler.text); } catch (Exception) { }
        if (rep?.badges == null || rep.badges.Length == 0) { done("Aucun badge cette fois."); yield break; }

        var noms = new string[rep.badges.Length];
        for (int i = 0; i < noms.Length; i++) noms[i] = rep.badges[i].nom;
        done("Badges : " + string.Join("  ·  ", noms));
    }

    static Config ReadCache()
    {
        try { return File.Exists(CachePath) ? Parse(File.ReadAllText(CachePath)) : null; }
        catch (Exception) { return null; }
    }

    /// <summary>Lit une config et rejette les valeurs absurdes (le serveur valide déjà, double sécurité).</summary>
    static Config Parse(string json)
    {
        try
        {
            var c = JsonUtility.FromJson<Config>(json);
            if (c?.niveau == null || c.messages == null) return null;
            if (c.niveau.chronoSec < 60 || c.niveau.penaliteSec < 0 || c.niveau.coupureSec < 3) return null;
            return c;
        }
        catch (Exception) { return null; }
    }
}
