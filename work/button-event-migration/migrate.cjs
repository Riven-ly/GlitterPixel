const fs = require('node:fs');
const path = require('node:path');
const out = __dirname;
const project = path.resolve(out, '../..');
const inventory = JSON.parse(fs.readFileSync(path.join(out, 'inventory.json'), 'utf8'));
const items = inventory.filter(row => row.calls.length).map(row => ({
  prefabPath: row.asset, gameObjectPath: row.path, componentType: 'UnityEngine.UI.Button',
  propertyPath: 'm_OnClick.m_PersistentCalls.m_Calls.Array.size', value: '0'
}));

function bind(panel, propertyPath, referenceGameObjectPath, referenceComponentType) {
  items.push({prefabPath: `Assets/Resources/UI/Panel/${panel}.prefab`, componentType: `GlitterPixel.${panel}`,
    propertyPath, referenceGameObjectPath, referenceComponentType});
}
bind('GlitterSettingsPanel', 'closeButton', 'Root/Panel/Close', 'UnityEngine.UI.Button');
bind('GlitterSettingsPanel', 'shade', 'Shade', 'GlitterPixel.GlitterDialogShade');
bind('GlitterSkinPickerPanel', 'closeButton', 'Root/SkinList/Close', 'UnityEngine.UI.Button');
bind('GlitterSkinPickerPanel', 'shade', 'Shade', 'GlitterPixel.GlitterDialogShade');
bind('GlitterToolPurchasePanel', 'closeButton', 'Root/PurchaseCard/Close', 'UnityEngine.UI.Button');
bind('GlitterToolUnlockedPanel', 'closeButton', 'Root/UnlockCard/Close', 'UnityEngine.UI.Button');
for (const panel of ['GlitterSettingsPanel', 'GlitterSkinPickerPanel']) items.push({
  prefabPath: `Assets/Resources/UI/Panel/${panel}.prefab`, gameObjectPath: 'Shade',
  componentType: 'GlitterPixel.GlitterDialogShade', propertyPath: 'pressed.m_PersistentCalls.m_Calls.Array.size', value: '0'
});
items.push({prefabPath: 'Assets/Resources/UI/Panel/GlitterCompletionPanel.prefab',
  componentType: 'GlitterPixel.GlitterCompletionView', propertyPath: 'shareRequested.m_PersistentCalls.m_Calls.Array.size', value: '0'});

async function call(body, dry = false) {
  const response = await fetch(`http://localhost:8090/skill/prefab_set_serialized_property_batch?expectInstance=GlitterPixel_61B6E2E0${dry ? '&mode=dryRun&wire=v2' : ''}`, {
    method: 'POST', headers: {'Content-Type': 'application/json'}, body: JSON.stringify(body)
  });
  const result = await response.json();
  if (!response.ok || (dry ? !result.valid || !result.authorization?.allowed : result.status !== 'success' || !result.result?.success)) {
    throw new Error(JSON.stringify(result));
  }
  return result;
}

(async () => {
  fs.mkdirSync(path.join(out, 'before'), {recursive: true});
  for (const asset of new Set(items.map(item => item.prefabPath))) {
    const backup = path.join(out, 'before', path.basename(asset));
    if (!fs.existsSync(backup)) fs.copyFileSync(path.join(project, asset), backup);
  }
  fs.writeFileSync(path.join(out, 'plan.json'), JSON.stringify(items, null, 2));
  for (let start = Number(process.argv[2] || 0); start < items.length; start += 40) {
    const chunk = items.slice(start, start + 40), body = {items: JSON.stringify(chunk)};
    const dry = await call(body, true);
    fs.writeFileSync(path.join(out, `batch-${start}-dryrun.json`), JSON.stringify(dry, null, 2));
    const result = await call(body);
    fs.writeFileSync(path.join(out, `batch-${start}-result.json`), JSON.stringify(result, null, 2));
    const writes = result.result.results.reduce((total, asset) => total + asset.results.length, 0);
    if (writes !== chunk.length || result.result.failCount) throw new Error('Incomplete batch: ' + start);
    console.log(JSON.stringify({start, writes, failures: result.result.failCount}));
  }
})().catch(error => {console.error(error); process.exitCode = 1;});
