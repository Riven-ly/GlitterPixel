const fs = require('node:fs');
const path = require('node:path');
const out = __dirname;
const project = path.resolve(out, '../..');
const panels = ['GlitterSettingsPanel', 'GlitterSkinPickerPanel', 'GlitterToolPurchasePanel', 'GlitterToolUnlockedPanel'];
const open = 'Assets/Animation/UIPanel/GeneralOpenPanelAnim.anim';
const hide = 'Assets/Animation/UIPanel/GeneralHidePanelAnim.anim';
const readJson = file => JSON.parse(fs.readFileSync(file, 'utf8').replace(/^\uFEFF/, ''));
const writeJson = (file, value) => fs.writeFileSync(path.join(out, file), JSON.stringify(value, null, 2));
const step = (skill, args) => ({skill, args});
const field = (componentType, propertyPath, extra) => step('prefab_set_serialized_property', {componentType, propertyPath, ...extra});

async function call(skill, args, dry = false) {
  const response = await fetch(`http://localhost:8090/skill/${skill}?expectInstance=GlitterPixel_61B6E2E0${dry ? '&mode=dryRun&wire=v2' : ''}`, {
    method: 'POST', headers: {'Content-Type': 'application/json'}, body: JSON.stringify(args)
  });
  const value = await response.json();
  if (!response.ok || (dry ? !value.valid || !value.authorization?.allowed : value.status !== 'success' || value.result?.success === false)) throw new Error(JSON.stringify(value));
  return value;
}

(async () => {
  fs.mkdirSync(path.join(out, 'before'), {recursive: true});
  for (const name of panels) {
    const prefabPath = `Assets/Resources/UI/Panel/${name}.prefab`;
    const backup = path.join(out, 'before', `${name}.prefab`);
    if (!fs.existsSync(backup)) fs.copyFileSync(path.join(project, prefabPath), backup);
    const nodes = readJson(path.join(process.env.TEMP, `${name}-hierarchy.json`)).result.nodes;
    if (nodes.some(n => n.gameObjectPath === 'Root')) throw new Error(`${name} already has a Root`);
    const components = (await call('prefab_list_components', {prefabPath, gameObjectPath: 'Shade'})).result.components;
    // Keep the existing UI layer while turning a duplicate shade into the empty animation wrapper.
    const steps = [step('prefab_duplicate_gameobject', {gameObjectPath: 'Shade', newName: 'Root'})];
    for (const c of [...components].reverse()) if (c.componentType !== 'UnityEngine.RectTransform') {
      steps.push(step('prefab_remove_component', {gameObjectPath: 'Root', componentType: c.componentType, componentIndex: c.componentIndex}));
    }
    steps.push(
      step('prefab_add_component', {gameObjectPath: 'Root', componentType: 'UnityEngine.CanvasGroup'}),
      step('prefab_set_transform', {gameObjectPath: 'Root', anchorMinX: 0, anchorMinY: 0, anchorMaxX: 1, anchorMaxY: 1, pivotX: .5, pivotY: .5, anchoredPosX: 0, anchoredPosY: 0, sizeDeltaX: 0, sizeDeltaY: 0, scaleX: 1, scaleY: 1, scaleZ: 1}),
      step('prefab_add_component', {componentType: 'UnityEngine.Animation'}),
      field('UnityEngine.Animation', 'm_Animation', {assetPath: open}),
      field('UnityEngine.Animation', 'm_Animations.Array.size', {value: '2'}),
      field('UnityEngine.Animation', 'm_Animations.Array.data[0]', {assetPath: hide}),
      field('UnityEngine.Animation', 'm_Animations.Array.data[1]', {assetPath: open}),
      field('UnityEngine.Animation', 'm_PlayAutomatically', {value: 'true'}),
      field('UnityEngine.Animation', 'm_WrapMode', {value: '0'}),
      field(`GlitterPixel.${name}`, 'panelAnim', {referenceGameObjectPath: '', referenceComponentType: 'UnityEngine.Animation'})
    );
    for (const n of nodes) if (n.parentPath === '' && n.gameObjectPath !== 'Shade') {
      steps.push(step('prefab_set_parent', {gameObjectPath: n.gameObjectPath, parentPath: 'Root', worldPositionStays: true}));
      steps.push(step('prefab_set_transform', {
        gameObjectPath: `Root/${n.gameObjectPath}`, anchoredPosX: n.anchoredPosition.x, anchoredPosY: n.anchoredPosition.y,
        anchorMinX: n.anchorMin.x, anchorMinY: n.anchorMin.y, anchorMaxX: n.anchorMax.x, anchorMaxY: n.anchorMax.y,
        pivotX: n.pivot.x, pivotY: n.pivot.y, sizeDeltaX: n.sizeDelta.x, sizeDeltaY: n.sizeDelta.y
      }));
    }
    const args = {prefabPath, steps: JSON.stringify(steps)};
    writeJson(`${name}-plan.json`, args);
    writeJson(`${name}-dryrun.json`, await call('prefab_edit_batch', args, true));
    const result = await call('prefab_edit_batch', args);
    writeJson(`${name}-result.json`, result);
    console.log(JSON.stringify({panel: name, success: result.result.success, steps: steps.length}));
  }
})().catch(error => {console.error(error); process.exitCode = 1;});
