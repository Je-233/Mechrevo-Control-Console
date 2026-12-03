import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { appendFile, mkdir, mkdtemp, readFile, writeFile } from 'node:fs/promises';
import { join } from 'node:path';
import { createInterface } from 'node:readline';
import test from 'node:test';
import { setTimeout as delay } from 'node:timers/promises';
import { fileURLToPath } from 'node:url';

const archive = new URL('../blender/results/game-pl1-981d510313db424ea86fbc18b040e447.jsonl', import.meta.url);
const watcher = fileURLToPath(new URL('./watch-no-load.mjs', import.meta.url));
const [header, before, applied, cleanup] = (await readFile(archive, 'utf8')).trim().split('\n').map(JSON.parse);
const replayDir = fileURLToPath(new URL('./acceptance/replay/', import.meta.url));
await mkdir(replayDir, { recursive: true });

test('signal only after both live reads finish and stop if cleanup already started', async t => {
    for (const alreadyRestoring of [false, true]) {
        const dir = await mkdtemp(join(replayDir, alreadyRestoring ? 'closed-' : 'open-'));
        const child = spawn(process.execPath, [watcher, dir], { windowsHide: true });
        t.after(() => { if (child.exitCode === null) child.kill(); });
        const exit = once(child, 'exit');
        const stdout = createInterface({ input: child.stdout });
        const lines = stdout[Symbol.asyncIterator]();
        let stderr = '';
        child.stderr.setEncoding('utf8').on('data', chunk => { stderr += chunk; });
        assert.equal((await lines.next()).value, 'READY');
        const input = join(dir, `game-pl1-${header.runId.replaceAll('-', '')}.jsonl`);
        const live = structuredClone(applied);
        live.FirmwareReadTiming.EndUtc = new Date().toISOString();
        const pending = { ...live, Firmware: before.Firmware };
        if (alreadyRestoring) {
            await writeFile(input, [header, before, live, cleanup].map(row => JSON.stringify(row)).join('\n') + '\n');
            assert.equal((await exit)[0], 1);
            assert.match(stderr, /Recovery has already started/);
        } else {
            const next = lines.next();
            await writeFile(input, [header, before, pending].map(row => JSON.stringify(row)).join('\n') + '\n' + JSON.stringify(live));
            assert.equal(await Promise.race([next, delay(420, 'waiting')]), 'waiting');
            await appendFile(input, '\n');
            const signal = JSON.parse((await next).value);
            assert.deepEqual([signal.status, signal.runId, signal.windowId], ['applied', header.runId, before.Window.Id]);
            assert.equal((await exit)[0], 0);
        }
    }
});
