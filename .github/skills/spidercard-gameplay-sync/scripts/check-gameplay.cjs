'use strict';

// 对照当前工程和正式服务，不启动、重启或写入看板。
const path = require('node:path');
const { createHash } = require('node:crypto');
const { isDeepStrictEqual } = require('node:util');

const game = path.resolve(__dirname, '../../../..');
const board = path.resolve(game, '../../SpiderCardBoard');
const port = Number(process.env.PORT || 4178);
const key = (entry) => entry.category + '/' + entry.id;

function byId(entries) {
  const index = new Map();
  for (const entry of entries) {
    if (index.has(key(entry))) throw Error('重复玩法 ' + key(entry));
    index.set(key(entry), entry);
  }
  return index;
}

async function check() {
  if (!Number.isInteger(port) || port < 1 || port > 65535) throw Error('无效的看板端口');
  const origin = 'http://127.0.0.1:' + port;
  const request = async (route, method = 'GET') => {
    const res = await fetch(origin + route, { method, redirect: 'error', signal: AbortSignal.timeout(5000) });
    if (!res.ok) throw Error(route + ' HTTP ' + res.status);
    return res;
  };
  const home = await request('/', 'HEAD');
  const identity = createHash('sha256').update(board).digest('hex');
  if (home.headers.get('x-taskboard-root') !== identity) throw Error('端口对应的服务不属于 ' + board);

  process.env.SPIDERCARD_PROJECT = game;
  const local = require(path.join(board, 'gameplay.js')).catalog(board);
  const live = await (await request('/api/projects/SC/gameplay')).json();
  const expected = byId(local.entries);
  const actual = byId(live.entries);
  const errors = [];
  for (const id of new Set([...expected.keys(), ...actual.keys()])) {
    if (!isDeepStrictEqual(expected.get(id), actual.get(id))) errors.push('原站与本地条目不一致 ' + id);
  }
  if (!isDeepStrictEqual(local.presets, live.presets)) errors.push('原站与本地纸牌预设不一致');

  for (const arg of process.argv.slice(2)) {
    const removed = arg.startsWith('!');
    const id = removed ? arg.slice(1) : arg;
    if (!/^[^/]+\/[^/]+$/.test(id)) throw Error('请使用 分类/ID 或 !分类/ID');
    if (removed) {
      if (actual.has(id)) errors.push('原站仍有已移除条目 ' + id);
      else console.log('已核对原站无此条目', id);
    } else if (!actual.has(id)) errors.push('原站缺少 ' + id);
    else console.log(JSON.stringify(actual.get(id), null, 2));
  }
  if (errors.length) throw Error(errors.join('\n'));
  console.log(origin + '/?project=SC#ideas', actual.size, '项玩法和', Object.keys(live.presets).length,
    '条预设与本地目录一致。请另行对照游戏代码与实测核对手写规则。');
}

check().catch((error) => {
  console.error('玩法核对失败', error.message, error.cause?.message || '');
  process.exitCode = 1;
});
