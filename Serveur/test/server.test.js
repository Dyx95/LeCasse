// Tests du serveur : node --test (depuis le dossier Serveur).
// Chaque test démarre le serveur sur un port libre avec un dossier de données temporaire.

'use strict';

const test = require('node:test');
const assert = require('node:assert');
const fs = require('fs');
const os = require('os');
const path = require('path');

const dataDir = fs.mkdtempSync(path.join(os.tmpdir(), 'lecasse-'));
fs.copyFileSync(path.join(__dirname, '..', 'data', 'config.json'), path.join(dataDir, 'config.json'));
process.env.DATA_DIR = dataDir;
process.env.ADMIN_TOKEN = 'secret-test';
const { server } = require('../server.js');

let base;
test.before(() => new Promise(r => server.listen(0, () => { base = `http://127.0.0.1:${server.address().port}`; r(); })));
test.after(() => { server.close(); fs.rmSync(dataDir, { recursive: true, force: true }); });

const partie = extra => ({ resultat: 'victoire', difficulte: 'normal', tempsRestantSec: 400, dureeSec: 500, erreurs: 0, etapes: 5, reseau: true, ...extra });
const post = body => fetch(`${base}/api/parties`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });

test('le jeu reçoit seulement le niveau actif', async () => {
  const c = await (await fetch(`${base}/api/config`)).json();
  assert.strictEqual(c.niveau.id, 'normal');
  assert.strictEqual(c.niveau.chronoSec, 900);
  assert.ok(c.messages.coffre);
  assert.strictEqual(c.niveaux, undefined);
});

test('une victoire sans faute et rapide débloque trois badges', async () => {
  const r = await post(partie());
  assert.strictEqual(r.status, 201);
  const ids = (await r.json()).badges.map(b => b.id).sort();
  assert.deepStrictEqual(ids, ['eclair', 'premier_casse', 'sans_faute']);
});

test('une défaite ne débloque aucun badge', async () => {
  const r = await post(partie({ resultat: 'defaite', tempsRestantSec: 0, erreurs: 4, etapes: 2 }));
  assert.deepStrictEqual((await r.json()).badges, []);
});

test('un résultat invalide est refusé', async () => {
  const r = await post(partie({ erreurs: -1, resultat: 'triche' }));
  assert.strictEqual(r.status, 400);
  assert.strictEqual((await r.json()).erreurs.length, 2);
});

test('les statistiques comptent les parties enregistrées', async () => {
  const s = await (await fetch(`${base}/api/stats`)).json();
  assert.strictEqual(s.parties, 2);
  assert.strictEqual(s.victoires, 1);
  assert.strictEqual(s.tauxVictoire, 50);
  assert.strictEqual(s.badges['Sans faute'], 1);
});

test('modifier la config exige le jeton', async () => {
  const c = await (await fetch(`${base}/api/admin/config`)).json();
  c.difficulte = 'difficile';
  const put = token => fetch(`${base}/api/admin/config`, { method: 'PUT', headers: { 'Content-Type': 'application/json', 'X-Admin-Token': token }, body: JSON.stringify(c) });

  assert.strictEqual((await put('mauvais')).status, 401);
  const ok = await put('secret-test');
  assert.strictEqual(ok.status, 200);
  assert.strictEqual((await ok.json()).version, 2);

  const jeu = await (await fetch(`${base}/api/config`)).json();
  assert.strictEqual(jeu.niveau.id, 'difficile');
  assert.strictEqual(jeu.niveau.chronoSec, 600);
});

test('une config incohérente est refusée', async () => {
  const c = await (await fetch(`${base}/api/admin/config`)).json();
  c.difficulte = 'inexistant';
  c.niveaux[0].chronoSec = 5;
  const r = await fetch(`${base}/api/admin/config`, { method: 'PUT', headers: { 'Content-Type': 'application/json', 'X-Admin-Token': 'secret-test' }, body: JSON.stringify(c) });
  assert.strictEqual(r.status, 400);
  assert.strictEqual((await r.json()).erreurs.length, 2);
});
