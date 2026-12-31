// فحص دخان بلا تبعيات: سلامة نحو السكربتات، عدم تكرار المعرّفات، ووجود تصفير إدخال المملكة عند فقدان التركيز
import { readFileSync } from "node:fs";
import { Script } from "node:vm";
import assert from "node:assert/strict";

const html = readFileSync(new URL("../index.html", import.meta.url), "utf8");
const scripts = [...html.matchAll(/<script(?![^>]*src)[^>]*>([\s\S]*?)<\/script>/g)].map(m => m[1]);
assert.ok(scripts.length >= 2, "expected inline game scripts");
for (const s of scripts) new Script(s); // يرمي عند أي خطأ نحو

const ids = [...html.matchAll(/ id="([^"]+)"/g)].map(m => m[1]);
assert.equal(new Set(ids).size, ids.length, "duplicate element ids");

assert.ok(html.includes("function resetKingdomInput()"), "kingdom input reset missing");
assert.ok(html.includes('document.addEventListener("visibilitychange"'), "visibility handler missing");
assert.ok(html.includes("speechSynthesis.pause()"), "dialogue must pause, not skip, when hidden");
assert.ok(html.includes("khufu-kingdom-save-v1"), "persistent kingdom save missing");
assert.ok(html.includes("function buildResidents()"), "daily-life residents missing");
assert.ok(html.includes("function npcRoutineTarget(npc)"), "npc daily routine missing");
assert.ok(html.includes("يحرث ويحصد في حقل القمح"), "farmer routine missing");
assert.ok(html.includes("يصطاد على ضفة النيل"), "fisher routine missing");
assert.ok(html.includes("function empireAction(id)"), "empire actions missing");
assert.ok(html.includes("رحلة الإمبراطورية"), "empire journey missing");
assert.ok(html.includes("function startFromZero()"), "start from zero missing");
assert.ok(html.includes("ابنِ درجة هرمك"), "pyramid building missing");
assert.ok(html.includes("khufu-adventure-save-v1"), "persistent adventure save missing");
assert.ok(html.includes("function loadAdventureSave()"), "adventure save loader missing");
assert.ok(html.includes("var DAILY_POOL="), "daily resident quests missing");
assert.ok(html.includes("function talkDaily(npc)"), "daily quest talk missing");
assert.ok(html.includes("حوري الفلاح") && html.includes("خع الحداد"), "daily givers missing");
assert.ok(html.includes("function updateFestival(dt)"), "seasonal festival procession missing");
assert.ok(html.includes("عيد الفيضان") && html.includes("عيد الحصاد"), "festival names missing");
assert.ok(html.includes("InstancedMesh"), "instanced city detail missing");
assert.ok(html.includes("K._frameEma"), "adaptive performance governor missing");
assert.ok(html.includes("function buildNamePlates()"), "resident name plates missing");
assert.ok(html.includes("function updateNamePlates()"), "name plate distance fade missing");
assert.ok(html.includes("npc.marker.position.y=4.62"), "quest marker must sit above name plate");
assert.ok(html.includes("can-scroll-down"), "scroll hint for clipped panels missing");
assert.ok(html.includes("function refreshScrollHints()"), "scroll hint updater missing");
assert.ok(html.includes(".k-panel{position:fixed"), "kingdom panel must use full viewport height");
assert.ok(html.includes("#ovStart .panel{max-width:780px"), "start panel widened so weapons show");
assert.ok(html.includes(".k-hud .k-title{line-height:1.55"), "kingdom title clipping fix missing");
assert.ok(html.includes("function buildSky()"), "gradient sky dome missing");
assert.ok(html.includes("function makeNile()"), "nile shader missing");
assert.ok(html.includes("function updateEnv(dt)"), "environment updater missing");
assert.ok(html.includes("K.birdWings"), "bird flocks missing");
assert.ok(html.includes("function swayMat"), "wind sway missing");
assert.ok(html.includes("function envTexture"), "procedural textures missing");
assert.ok(html.includes("setDetail"), "person LOD missing");
assert.ok(html.includes("env-v2"), "environment batch marker missing");
console.log(`smoke ok: ${scripts.length} scripts, ${ids.length} unique ids`);
