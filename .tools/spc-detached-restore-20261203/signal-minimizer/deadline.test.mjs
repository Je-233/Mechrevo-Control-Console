import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { join } from 'node:path';
import test from 'node:test';
import { runInNewContext } from 'node:vm';

const watcher = new URL('../../spc-minimized-restore/watch-no-load.mjs', import.meta.url);
const source = (await readFile(watcher, 'utf8')).replace(/^import .*;\r?\n/gm, '')
    .replaceAll('import.meta.url', 'watcherUrl');
const archive = new URL('../../blender/results/game-pl1-938bf36639324a4287c8ebd1e21c8e4a.jsonl', import.meta.url);
const rows = (await readFile(archive, 'utf8')).trim().split('\n').map(JSON.parse).slice(0, 3);
const name = `game-pl1-${rows[0].runId.replaceAll('-', '')}.jsonl`;

async function replay(confirmed) {
    let clock = 0;
    const output = [];
    const wall = Date.parse('2026-12-03T07:00:00Z');
    const context = {
        process: { argv: ['node', 'watcher', '/virtual'] }, join, watcherUrl: watcher.href,
        performance: { now: () => clock },
        Date: { now: () => wall + clock, parse: Date.parse },
        console: { log: line => output.push(line) },
        readdir: async () => clock < 660_000 ? [] : [name],
        readFile: async () => {
            const live = structuredClone(rows);
            live[2].FirmwareReadTiming.EndUtc = new Date(wall + clock).toISOString();
            if (!confirmed) live.pop();
            return live.map(row => JSON.stringify(row)).join('\n') + '\n';
        },
        delay: async () => {
            clock += 660_000;
            if (clock > 1_320_000) throw new Error('A pending new run was not bounded');
        }
    };
    await runInNewContext(`(async () => {\n${source}\n})()`, context);
    return output;
}

test('an eleven-minute setup wait still accepts a fresh dual confirmation', async () => {
    const output = await replay(true);
    assert.equal(output[0], 'READY');
    assert.deepEqual(JSON.parse(output[1]), {
        status: 'applied', runId: '938bf366-3932-4a42-87c8-ebd1e21c8e4a',
        windowId: rows[1].Window.Id, confirmedAtUtc: '2026-12-03T07:11:00.000Z'
    });
    assert.equal(output.length, 2);
});

test('a new run that never confirms still reaches the ten-minute deadline', async () => {
    await assert.rejects(replay(false), /No confirmed no-load run/);
});
