// Serveur de données du Casse.
//
// Le jeu (Unity) lui demande au lancement la configuration des parties : niveau de difficulté actif,
// chrono, pénalité, durée de la coupure de courant et textes affichés aux joueurs. Le master lui envoie
// le résultat de chaque partie ; le serveur l'enregistre et répond avec les badges débloqués.
// Tout est modifiable sans recompiler le jeu : page d'administration (/) ou fichier data/config.json.
//
// Aucune dépendance : seulement les modules intégrés de Node.js (>= 18). Lancement : node server.js
// Variables d'environnement : PORT (3000), ADMIN_TOKEN (« lecasse »), DATA_DIR (./data).

'use strict';

const http = require('http');
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');

const PORT = Number(process.env.PORT) || 3000;
const ADMIN_TOKEN = process.env.ADMIN_TOKEN || 'lecasse';
const DATA_DIR = process.env.DATA_DIR || path.join(__dirname, 'data');
const CONFIG_FILE = path.join(DATA_DIR, 'config.json');
const PARTIES_FILE = path.join(DATA_DIR, 'parties.json');
const ADMIN_PAGE = path.join(__dirname, 'public', 'admin.html');
const MAX_BODY = 32 * 1024; // une config ou un résultat tient largement dans 32 Ko

// ---------- Stockage (fichiers JSON) ----------

function readJson(file, fallback) {
  try {
    return JSON.parse(fs.readFileSync(file, 'utf8'));
  } catch (e) {
    if (e.code !== 'ENOENT') console.error(`Lecture impossible de ${file} :`, e.message);
    return fallback;
  }
}

// Écriture dans un fichier temporaire puis renommage : un arrêt brutal ne laisse jamais un JSON à moitié écrit.
function writeJson(file, data) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  const tmp = `${file}.tmp`;
  fs.writeFileSync(tmp, JSON.stringify(data, null, 2) + '\n', 'utf8');
  fs.renameSync(tmp, file);
}

const loadConfig = () => readJson(CONFIG_FILE, null);
const loadParties = () => readJson(PARTIES_FILE, []);

// ---------- Validation ----------

const isInt = (v, min, max) => Number.isInteger(v) && v >= min && v <= max;
const isText = (v, max) => typeof v === 'string' && v.trim().length > 0 && v.length <= max;
const MESSAGE_KEYS = ['bureau', 'electricite', 'alarme', 'coffre', 'diamant'];
const BADGE_CONDITIONS = ['victoire', 'maxErreurs', 'minTempsRestantSec', 'difficulte'];

/** Renvoie la liste des erreurs d'une config (vide si elle est valide). */
function validateConfig(c) {
  const err = [];
  if (!c || typeof c !== 'object') return ['La config doit être un objet JSON.'];

  if (!Array.isArray(c.niveaux) || c.niveaux.length === 0) err.push('« niveaux » doit être une liste non vide.');
  else {
    const ids = new Set();
    c.niveaux.forEach((n, i) => {
      const at = `niveaux[${i}]`;
      if (!/^[a-z0-9_-]{1,20}$/.test(n.id || '')) err.push(`${at}.id : lettres minuscules, chiffres, - ou _ (20 max).`);
      else if (ids.has(n.id)) err.push(`${at}.id « ${n.id} » existe déjà.`);
      ids.add(n.id);
      if (!isText(n.nom, 30)) err.push(`${at}.nom : texte de 1 à 30 caractères.`);
      if (!isInt(n.chronoSec, 60, 3600)) err.push(`${at}.chronoSec : entier entre 60 et 3600.`);
      if (!isInt(n.penaliteSec, 0, 300)) err.push(`${at}.penaliteSec : entier entre 0 et 300.`);
      if (!isInt(n.coupureSec, 3, 120)) err.push(`${at}.coupureSec : entier entre 3 et 120.`);
    });
    if (!ids.has(c.difficulte)) err.push('« difficulte » doit être l\'id d\'un des niveaux.');
  }

  if (!c.messages || typeof c.messages !== 'object') err.push('« messages » manquant.');
  else MESSAGE_KEYS.forEach(k => { if (!isText(c.messages[k], 120)) err.push(`messages.${k} : texte de 1 à 120 caractères.`); });

  if (!Array.isArray(c.badges)) err.push('« badges » doit être une liste.');
  else c.badges.forEach((b, i) => {
    const at = `badges[${i}]`;
    if (!/^[a-z0-9_-]{1,30}$/.test(b.id || '')) err.push(`${at}.id invalide.`);
    if (!isText(b.nom, 30)) err.push(`${at}.nom : texte de 1 à 30 caractères.`);
    if (!b.conditions || typeof b.conditions !== 'object') err.push(`${at}.conditions manquant.`);
    else Object.keys(b.conditions).forEach(k => {
      if (!BADGE_CONDITIONS.includes(k)) err.push(`${at}.conditions.${k} : condition inconnue.`);
    });
  });
  return err;
}

const RESULTATS = ['victoire', 'defaite'];

function validatePartie(p) {
  const err = [];
  if (!p || typeof p !== 'object') return ['Le résultat doit être un objet JSON.'];
  if (!RESULTATS.includes(p.resultat)) err.push('resultat : « victoire » ou « defaite ».');
  if (!/^[a-z0-9_-]{1,20}$/.test(p.difficulte || '')) err.push('difficulte invalide.');
  if (!isInt(p.tempsRestantSec, 0, 3600)) err.push('tempsRestantSec : entier entre 0 et 3600.');
  if (!isInt(p.dureeSec, 0, 36000)) err.push('dureeSec : entier entre 0 et 36000.');
  if (!isInt(p.erreurs, 0, 1000)) err.push('erreurs : entier entre 0 et 1000.');
  if (!isInt(p.etapes, 0, 5)) err.push('etapes : entier entre 0 et 5.');
  if (typeof p.reseau !== 'boolean') err.push('reseau : booléen.');
  return err;
}

// ---------- Logique ----------

/** Ce que le jeu reçoit : seulement le niveau actif, pas toute la liste. */
function configForGame(c) {
  const niveau = c.niveaux.find(n => n.id === c.difficulte);
  return { version: c.version, niveau, messages: c.messages };
}

/** Un badge est gagné si toutes ses conditions sont vraies pour la partie. */
function earnedBadges(c, p) {
  return c.badges.filter(b => {
    const k = b.conditions;
    if (k.victoire !== undefined && (p.resultat === 'victoire') !== k.victoire) return false;
    if (k.maxErreurs !== undefined && p.erreurs > k.maxErreurs) return false;
    if (k.minTempsRestantSec !== undefined && p.tempsRestantSec < k.minTempsRestantSec) return false;
    if (k.difficulte !== undefined && p.difficulte !== k.difficulte) return false;
    return true;
  }).map(b => ({ id: b.id, nom: b.nom }));
}

function computeStats(parties) {
  const victoires = parties.filter(p => p.resultat === 'victoire');
  const parDifficulte = {};
  const badges = {};
  for (const p of parties) {
    const d = (parDifficulte[p.difficulte] ??= { parties: 0, victoires: 0 });
    d.parties++;
    if (p.resultat === 'victoire') d.victoires++;
    for (const b of p.badges || []) badges[b.nom] = (badges[b.nom] || 0) + 1;
  }
  const moyenne = xs => (xs.length ? Math.round((xs.reduce((a, b) => a + b, 0) / xs.length) * 10) / 10 : null);
  return {
    parties: parties.length,
    victoires: victoires.length,
    tauxVictoire: parties.length ? Math.round((100 * victoires.length) / parties.length) : null,
    meilleurTempsRestantSec: victoires.length ? Math.max(...victoires.map(p => p.tempsRestantSec)) : null,
    moyenneErreurs: moyenne(parties.map(p => p.erreurs)),
    dureeMoyenneSec: moyenne(parties.map(p => p.dureeSec)),
    parDifficulte,
    badges,
    dernieres: parties.slice(-10).reverse(),
  };
}

// ---------- HTTP ----------

function send(res, status, body) {
  const json = typeof body !== 'string';
  res.writeHead(status, {
    'Content-Type': json ? 'application/json; charset=utf-8' : 'text/html; charset=utf-8',
    'Cache-Control': 'no-store',
    'Access-Control-Allow-Origin': '*',
    'Access-Control-Allow-Headers': 'Content-Type, X-Admin-Token',
    'Access-Control-Allow-Methods': 'GET, POST, PUT, OPTIONS',
  });
  res.end(json ? JSON.stringify(body) : body);
}

function readBody(req) {
  return new Promise((resolve, reject) => {
    let size = 0;
    const chunks = [];
    req.on('data', chunk => {
      size += chunk.length;
      if (size > MAX_BODY) { reject(Object.assign(new Error('Corps trop volumineux.'), { status: 413 })); req.destroy(); return; }
      chunks.push(chunk);
    });
    req.on('end', () => {
      try { resolve(JSON.parse(Buffer.concat(chunks).toString('utf8') || 'null')); }
      catch { reject(Object.assign(new Error('JSON invalide.'), { status: 400 })); }
    });
    req.on('error', reject);
  });
}

// Comparaison à temps constant : la durée de la réponse ne révèle rien du jeton.
function isAdmin(req) {
  const given = Buffer.from(String(req.headers['x-admin-token'] || ''));
  const expected = Buffer.from(ADMIN_TOKEN);
  return given.length === expected.length && crypto.timingSafeEqual(given, expected);
}

async function handle(req, res) {
  const url = new URL(req.url, 'http://localhost');
  const route = `${req.method} ${url.pathname}`;

  if (req.method === 'OPTIONS') return send(res, 204, '');

  const config = loadConfig();
  if (!config && url.pathname.startsWith('/api')) return send(res, 500, { erreur: 'data/config.json introuvable ou illisible.' });

  switch (route) {
    case 'GET /':
    case 'GET /admin':
      return send(res, 200, fs.readFileSync(ADMIN_PAGE, 'utf8'));

    case 'GET /api/sante':
      return send(res, 200, { ok: true, version: config.version });

    // Appelé par le jeu au lancement
    case 'GET /api/config':
      return send(res, 200, configForGame(config));

    // Appelé par le master à la fin de chaque partie
    case 'POST /api/parties': {
      const p = await readBody(req);
      const err = validatePartie(p);
      if (err.length) return send(res, 400, { erreurs: err });
      const partie = {
        id: crypto.randomUUID(),
        date: new Date().toISOString(),
        resultat: p.resultat,
        difficulte: p.difficulte,
        tempsRestantSec: p.tempsRestantSec,
        dureeSec: p.dureeSec,
        erreurs: p.erreurs,
        etapes: p.etapes,
        reseau: p.reseau,
        badges: earnedBadges(config, p),
      };
      const parties = loadParties();
      parties.push(partie);
      writeJson(PARTIES_FILE, parties);
      console.log(`Partie ${partie.resultat} (${partie.difficulte}, ${partie.erreurs} erreur(s)) : ${partie.badges.map(b => b.nom).join(', ') || 'aucun badge'}`);
      return send(res, 201, { id: partie.id, badges: partie.badges });
    }

    case 'GET /api/stats':
      return send(res, 200, computeStats(loadParties()));

    // Administration : config complète (lecture libre, écriture avec jeton)
    case 'GET /api/admin/config':
      return send(res, 200, config);

    case 'PUT /api/admin/config': {
      if (!isAdmin(req)) return send(res, 401, { erreur: 'Jeton d\'administration invalide.' });
      const c = await readBody(req);
      const err = validateConfig(c);
      if (err.length) return send(res, 400, { erreurs: err });
      c.version = (config.version || 0) + 1; // le jeu affiche la version reçue dans ses logs
      writeJson(CONFIG_FILE, c);
      console.log(`Config v${c.version} enregistrée (niveau actif : ${c.difficulte}).`);
      return send(res, 200, c);
    }

    default:
      return send(res, 404, { erreur: `Route inconnue : ${route}` });
  }
}

const server = http.createServer((req, res) => {
  handle(req, res).catch(e => {
    if (!e.status) console.error(e);
    send(res, e.status || 500, { erreur: e.status ? e.message : 'Erreur interne du serveur.' });
  });
});

// Vérifie la config au démarrage : mieux vaut refuser de démarrer que servir une config cassée au jeu.
if (require.main === module) {
  const err = validateConfig(loadConfig());
  if (err.length) {
    console.error('data/config.json invalide :\n - ' + err.join('\n - '));
    process.exit(1);
  }
  server.listen(PORT, () => {
    console.log(`Serveur du Casse sur http://localhost:${PORT} (admin : /, API : /api/config)`);
    if (ADMIN_TOKEN === 'lecasse') console.log('Jeton d\'administration par défaut : changez-le avec ADMIN_TOKEN en production.');
  });
}

module.exports = { server, validateConfig, validatePartie, earnedBadges, computeStats, configForGame };
