import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { copyFileSync, existsSync, mkdirSync, readFileSync, realpathSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { setTimeout as delay } from 'node:timers/promises';
import { fileURLToPath } from 'node:url';

const fixture = dirname(fileURLToPath(import.meta.url));
const scratch = resolve(fixture, '../../../.asd/tmp/saved-custody');
const { RIMWORLD_DIR: game, STEAM_EXE: steam, USERPROFILE: home } = process.env;
const [expectedHash, mode, runId] = process.argv.slice(2);
const helperId = 'lordkuper.equipmentsavedcustodyfixture';
const helper = 'EquipmentManager-SavedCustodyFixture';
const helperFiles = ['About/About.xml', '1.7/Defs/BenchmarkTools.xml', '1.7/Defs/SavedCustodyJobs.xml'];
const harmonyHash = '14f05294c3d35ea3e45b15e73de5ada2e5ffe61c6a867dcefd07dadcea517981';
const commonHash = '8fff38f920b7ce2349c22dc080c13aec7a57813500988d8082d70ad254d623c5';
const hash = (file) => createHash('sha256').update(readFileSync(file)).digest('hex');
const gamePids = () => [...execFileSync('tasklist.exe', ['/FO', 'CSV', '/NH', '/FI', 'IMAGENAME eq RimWorld.exe'],
  { encoding: 'utf8' }).matchAll(/"RimWorld\.exe","(\d+)"/gi)].map(match => Number(match[1]));
const require = (condition, detail) => { if (!condition) throw new Error(detail); };

try {
  require(/^[a-f0-9]{64}$/.test(expectedHash) && ['missing', 'invalid', 'opportunistic', 'suspended'].includes(mode) &&
    /^[a-zA-Z0-9-]+$/.test(runId), 'Usage: node run.mjs <expected DLL SHA-256> <missing|invalid|opportunistic|suspended> <fresh run identifier>');
  require(game && steam && home, 'Set RIMWORLD_DIR and STEAM_EXE in the Windows Steam environment');
  require(!gamePids().length, 'RimWorld is already running');
  const release = join(game, 'Mods/rimworld-equipmentmanager/1.7/Assemblies/LordKuper.EquipmentManager.dll');
  require(hash(release) === expectedHash, 'Installed release hash mismatch');
  const workshop = resolve(game, '../../workshop/content/294100');
  const harmony = join(workshop, '2009463077/1.7/Assemblies/0Harmony.dll');
  const localCommon = join(game, 'Mods/rimworld-common/1.7/Assemblies/LordKuper.Common.dll');
  const common = existsSync(localCommon) ? localCommon : join(workshop, '3531352422/1.7/Assemblies/LordKuper.Common.dll');
  require(hash(harmony) === harmonyHash, 'Harmony DLL hash mismatch');
  require(hash(common) === commonHash, 'Common DLL hash mismatch');
  const profile = join(scratch, `profile-${mode}-${runId}`);
  require(!existsSync(profile), 'Choose a fresh isolated profile');
  const artifact = join(profile, 'build');
  execFileSync('dotnet', ['build', join(fixture, 'SavedCustodyProbe.csproj'), '-c', 'Release', '--artifacts-path', artifact],
    { stdio: 'inherit', env: { ...process.env, SAVED_CUSTODY_HARMONY_DLL: harmony,
      SAVED_CUSTODY_COMMON_DLL: common, SAVED_CUSTODY_EM_DLL: release } });
  const modsDir = realpathSync(join(game, 'Mods'));
  const helperDir = join(modsDir, helper);
  if (existsSync(helperDir)) {
    require(realpathSync(helperDir) === helperDir, 'The fixture directory must be directly under Mods');
    const about = readFileSync(join(helperDir, 'About/About.xml'), 'utf8');
    require(about.match(/<packageId>\s*([^<]+?)\s*<\/packageId>/)?.[1] === helperId,
      'The existing fixture directory belongs to another package');
  }
  function stage(source, relativePath) {
    const target = join(helperDir, relativePath);
    const directory = dirname(target);
    mkdirSync(directory, { recursive: true });
    require(realpathSync(directory) === directory && (!existsSync(target) || realpathSync(target) === target),
      `Fixture staging path was redirected: ${relativePath}`);
    copyFileSync(source, target);
  }
  for (const file of helperFiles) stage(join(fixture, 'Package', file), file);
  const dll = 'EquipmentManager.Tests.dll';
  stage(join(artifact, 'bin', 'SavedCustodyProbe', 'release', dll), `1.7/Assemblies/${dll}`);
  const config = join(profile, 'Config');
  mkdirSync(config, { recursive: true });
  const activeMods = ['brrainz.harmony', 'ludeon.rimworld', 'lordkuper.common', 'lordkuper.equipmentmanager', helperId];
  const modList = activeMods.map(id => `<li>${id}</li>`).join('');
  writeFileSync(join(config, 'ModsConfig.xml'), `<ModsConfigData><version>1.7.5041 rev1065</version><activeMods>${modList}</activeMods><knownExpansions /></ModsConfigData>`);
  writeFileSync(join(config, 'Prefs.xml'), '<PrefsData><runInBackground>True</runInBackground></PrefsData>');
  writeFileSync(join(profile, 'EM-SAVED-CUSTODY-PROBE-OPT-IN'), 'Disposable saved work custody fixture.\n');

  const reportPath = join(profile, 'saved-custody.json');
  const profileArg = '-savedatafolder=' + profile.replaceAll('\\', '/');
  const modeArg = '-emsavedcustody=' + mode;
  console.log(`Starting isolated ${mode} custody case on ${expectedHash}`);
  execFileSync(steam, ['-applaunch', '294100', profileArg, modeArg, '-quicktest'],
    { stdio: 'ignore', windowsHide: true, timeout: 5000 });
  const deadline = Date.now() + 150000;
  while (!existsSync(reportPath) && Date.now() < deadline) await delay(2000);
  const playerLog = join(home, 'AppData/LocalLow/Ludeon Studios/RimWorld by Ludeon Studios/Logs/Player.log');
  const log = existsSync(playerLog) ? readFileSync(playerLog, 'utf8') : '';
  const header = log.slice(0, 2048);
  const pid = Number(header.match(/Process:\s+pid (\d+)/)?.[1]);
  const matchingLog = header.includes(profileArg) && header.includes(modeArg);
  if (matchingLog) {
    writeFileSync(join(profile, 'saved-custody.log'), log);
    if (pid && gamePids().includes(pid)) {
      execFileSync('taskkill.exe', ['/PID', String(pid)], { stdio: 'ignore', timeout: 5000 });
      for (let tries = 0; tries < 12 && gamePids().includes(pid); tries++) await delay(1000);
      require(!gamePids().includes(pid), 'The isolated saved custody game did not exit');
    }
  }
  require(matchingLog && existsSync(reportPath), 'No matching game log and saved custody report');
  const result = JSON.parse(readFileSync(reportPath, 'utf8'));
  const errors = log.split(/\r?\n/).filter(line => /\bERROR\b/.test(line));
  const { BeforeSave, AfterLoad, LaterEntry, LaterAfterTicks, BetweenJobs, DistinctEntry, AfterDistinct,
    Writes, MiningTool, PlantTool, Rifle } = result;
  console.log(JSON.stringify({ reportPath, ...result, gameErrors: errors.slice(0, 6) }, null, 2));
  require(result.Mode === mode && result.Hash === expectedHash && result.Game === '1.7.5041 rev1065' &&
    result.HarmonyHash === harmonyHash && result.CommonHash === commonHash &&
    result.Providers.includes(helperId) && !result.Error && !errors.length, 'Fixture prerequisites or runtime failed');
  if (mode === 'opportunistic' || mode === 'suspended') {
    const { QueuedJob, PrefixJob, QueuedStartTick, LoadedQueuedStartTick, FirstMiningRead } = result;
    const suspended = mode === 'suspended';
    require(QueuedStartTick >= 0 && LoadedQueuedStartTick === QueuedStartTick && QueuedJob !== PrefixJob &&
      BeforeSave.Job === PrefixJob && AfterLoad.Job === PrefixJob && AfterLoad.Primary === Rifle &&
      FirstMiningRead.Custody.Job === QueuedJob && FirstMiningRead.SetupCount === (suspended ? 2 : 1) && FirstMiningRead.PickTicks > 0 &&
      FirstMiningRead.MiningSpeed > 0,
    'The queued Mine did not survive load and reach its first mining read after loading');
    const equipped = FirstMiningRead.Custody.Primary === MiningTool;
    if (suspended) require(result.SavedSuspension && result.BeforeSuspension.SetupCount === 1 &&
      result.BeforeSuspension.Custody.Job === QueuedJob && result.BeforeSuspension.Custody.Primary === MiningTool,
    'The exact queued Mine did not first reach live work and persist suspension evidence');
    if (equipped) {
      require(FirstMiningRead.Custody.RifleInInventory && !FirstMiningRead.Custody.MiningInInventory &&
        Writes.some(write => write.Job === QueuedJob && write.Item === MiningTool),
      'First mining read did not use the exact carried tool');
    } else {
      require(FirstMiningRead.Custody.Primary === Rifle && FirstMiningRead.Custody.MiningInInventory &&
        !Writes.some(write => write.Job === QueuedJob),
      'Unexpected equipment or stat at the first mining read');
    }
    if (equipped === !suspended) {
      console.log(suspended ? 'PASS: The resumed suspended Mine preserved its saved primary.' :
        'PASS: The queued Mine equipped its exact tool for the first mining read.');
    } else {
      console.error(suspended ? `FAIL: Suspended Mine ${QueuedJob} overwrote its saved primary.` :
        `FAIL: Queued Mine ${QueuedJob} used its rifle instead of the exact carried tool for its first mining read.`);
      process.exitCode = 1;
    }
  } else {
    require(mode === 'missing' ? result.RecordAbsent && BeforeSave.Primary === Rifle :
      result.RecordToolBefore === 'Thing_' + PlantTool && result.RecordToolAfter === 'Thing_' + MiningTool &&
      BeforeSave.Primary === PlantTool && BeforeSave.RifleInInventory, 'Wrong saved custody precondition');
    require(AfterLoad.Primary === BeforeSave.Primary && AfterLoad.Job === BeforeSave.Job &&
      LaterEntry.Job === BeforeSave.Job && LaterAfterTicks.Job === BeforeSave.Job &&
      LaterEntry.Stage === 'SavedCustodyLater' && LaterAfterTicks.Stage === LaterEntry.Stage &&
      LaterAfterTicks.Tick >= LaterEntry.Tick + 20, 'The same saved job did not reach and remain in the later supported toil');
    require(BetweenJobs.Job !== BeforeSave.Job && BetweenJobs.Primary === BeforeSave.Primary && BetweenJobs.MiningInInventory &&
      DistinctEntry.Job !== BeforeSave.Job && DistinctEntry.Job !== BetweenJobs.Job && AfterDistinct.Job === DistinctEntry.Job &&
      DistinctEntry.Primary === MiningTool && AfterDistinct.Primary === MiningTool &&
      Writes.some(write => write.Job === DistinctEntry.Job && write.Item === MiningTool),
      'A distinct eligible work job did not equip the exact mining tool');
    const resumedWrites = Writes.filter(write => write.Job === BeforeSave.Job);
    const keptPrimary = LaterEntry.Primary === BeforeSave.Primary && LaterAfterTicks.Primary === BeforeSave.Primary &&
      LaterEntry.MiningInInventory && LaterAfterTicks.MiningInInventory &&
      (mode !== 'invalid' || LaterEntry.RifleInInventory && LaterAfterTicks.RifleInInventory) && !resumedWrites.length;
    if (keptPrimary) console.log('PASS: The resumed job preserved the saved primary through its later toil.');
    else {
      require(LaterEntry.Primary === MiningTool && LaterAfterTicks.Primary === MiningTool &&
        resumedWrites.some(write => write.Item === MiningTool), 'Unexpected outcome during resumed job observation');
      console.error(`FAIL: Resumed job ${BeforeSave.Job} equipped ${MiningTool} during its later toil instead of keeping ${BeforeSave.Primary}.`);
      process.exitCode = 1;
    }
  }
} catch (error) {
  console.error(error);
  process.exitCode = 2;
}
