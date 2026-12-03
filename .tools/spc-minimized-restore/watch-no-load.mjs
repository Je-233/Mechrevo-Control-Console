import { readdir, readFile } from 'node:fs/promises';
import { join } from 'node:path';
import { setTimeout as delay } from 'node:timers/promises';
import { fileURLToPath } from 'node:url';

const directory = process.argv[2] ?? fileURLToPath(new URL('../blender/results/', import.meta.url));
const journalName = /^game-pl1-([0-9a-f]{32})\.jsonl$/;
const existing = new Set(await readdir(directory));
let deadline = Infinity;
console.log('READY');

function matches(values, pl1) {
    return values?.Pl1 === pl1 && values.Pl2 === 80 && values.Pl4 === 165;
}

let confirmed = false;
while (performance.now() < deadline) {
    const names = (await readdir(directory)).filter(name => journalName.test(name) && !existing.has(name));
    if (names.length > 1) throw new Error('More than one new control journal appeared.');
    if (names.length === 1) {
        if (deadline === Infinity) deadline = performance.now() + 10 * 60_000;
        const name = names[0];
        const text = await readFile(join(directory, name), 'utf8');
        // Only parse newline-terminated records: the writer may be between bytes of the next row.
        const rows = text.split('\n').slice(0, -1).filter(line => line.trim()).map(line => JSON.parse(line));
        const header = rows[0];
        if (header && (header.withBlender !== false || header.captureId !== null ||
            header.runId?.replaceAll('-', '') !== journalName.exec(name)[1])) {
            throw new Error('This journal does not identify the expected no-load run.');
        }
        if (rows.some(row => ['before-restore', 'restored'].includes(row.Phase) || 'Recovery' in row)) {
            throw new Error('Recovery has already started. Leave the window as it is.');
        }
        const before = rows.find(row => row.Phase === 'before');
        const applied = rows.findLast(row => row.Phase === 'applied');
        if (before?.ReadError === null && matches(before.Window?.Values, 80) && matches(before.Firmware, 80) &&
            applied?.ReadError === null && before.Window.Id && before.Window.Id === applied.Window?.Id &&
            matches(applied.Window.Values, 75) && matches(applied.Firmware, 75)) {
            const time = applied.FirmwareReadTiming?.EndUtc;
            const age = Date.now() - Date.parse(time);
            if (!(age >= 0 && age < 30_000)) throw new Error('The live observation is outside the 30-second wait.');
            console.log(JSON.stringify({ status: 'applied', runId: header.runId, windowId: before.Window.Id, confirmedAtUtc: time }));
            confirmed = true;
            break;
        }
    }
    await delay(150);
}
if (!confirmed) throw new Error('No confirmed no-load run was observed within ten minutes after the new journal appeared.');
