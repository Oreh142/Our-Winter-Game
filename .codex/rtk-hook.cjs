// Only compact standalone Git summaries. Keep exact output for scripts and checks.
const fs = require('node:fs')
const path = require('node:path')
const { spawnSync } = require('node:child_process')

const rtk = path.join(__dirname, 'bin', 'rtk.exe')
if (process.platform !== 'win32' || !fs.existsSync(rtk)) return

const input = fs.readFileSync(0, 'utf8')
let event
try { event = JSON.parse(input) } catch { return }
const cmd = event.tool_input?.command
if (typeof cmd !== 'string' || /[\r\n]/.test(cmd)) return
if (!/^git (status|log(?: -(?:n )?\d+)?|diff(?: --(?:staged|cached))?(?: -- [\w./-]+)?)$/.test(cmd)) return

// Keep RTK's checks for the event type, permission mode and supported commands.
const result = spawnSync(rtk, ['hook', 'codex'], { input, encoding: 'utf8', timeout: 1500 })
if (result.status !== 0 || !result.stdout) return
const response = JSON.parse(result.stdout)
const updated = response.hookSpecificOutput?.updatedInput
if (updated?.command !== 'rtk ' + cmd) return

// PowerShell needs an explicit path because RTK is local to this checkout.
updated.command = "& '" + rtk.replaceAll("'", "''") + "' " + cmd
process.stdout.write(JSON.stringify(response))
