const fs = require('node:fs');
const path = require('node:path');
const dir = __dirname;
const positions = {
  TL: [[0,1],[0,1],[0,1]], TC: [[.5,1],[.5,1],[.5,1]], TR: [[1,1],[1,1],[1,1]],
  C: [[.5,.5],[.5,.5],[.5,.5]], RC: [[1,.5],[1,.5],[1,.5]], LC: [[0,.5],[0,.5],[.5,.5]],
  BL: [[0,0],[0,0],[0,0]], BC: [[.5,0],[.5,0],[.5,0]], BR: [[1,0],[1,0],[1,0]],
  F: [[0,0],[1,1],[.5,.5]], BS: [[0,0],[1,0],[.5,0]], TS: [[0,1],[1,1],[.5,1]],
  RS: [[1,0],[1,1],[1,1]], LS: [[0,0],[0,1],[0,1]]
};
const plans = new Map();
function assign(name, mode, ...paths) {
  if (!plans.has(name)) plans.set(name, new Map());
  for (const p of paths) plans.get(name).set(p, mode);
}
assign('GlitterHomePanel','TC','GameLogo');
assign('GlitterHomePanel','C','ProgressPreview','ProgressTrack','ProgressText');
assign('GlitterHomePanel','RC','GalleryEntry');
assign('GlitterHomePanel','BC','CurrentLevelButtonVisual','CurrentLevelButton');
assign('GlitterHomePanel','TR','SettingsButton','CoinBalanceDisplay');
assign('GlitterHomePanel','F','ProgressPreview/PreviewBackground','ProgressPreview/PreviewFrame','ProgressPreview/HitArea','ProgressTrack/Background');
assign('GlitterHomePanel','LS','ProgressTrack/ProgressFill');
assign('GlitterHomePanel','C','SettingsButton/Icon');
assign('GlitterGameplayPanel','F','WhiteBackground','BoardCanvasMask','BoardCanvasMask/BoardViewport','Effects/ToolCanvasMask');
assign('GlitterGameplayPanel','BS','ReservedBottomBackground','PaletteBackground','Palette');
assign('GlitterGameplayPanel','TC','StageProgress');
assign('GlitterGameplayPanel','TR','CoinBalance','Zoom');
assign('GlitterGameplayPanel','BL','Tool_hint','Tool_bomb','Tool_wand');
assign('GlitterGameplayPanel','BR','ChooseSkin','CycleSkin');
assign('GlitterGameplayPanel','C','Settings/Gear','Zoom/FourArrows','ChooseSkin/Icon','CycleSkin/Icon','HardLevelIntroduction/Card');
for (const p of ['TutorialGuide','IdleZoomGuide']) assign('GlitterGameplayPanel','C',p+'/Design1080x1920',p+'/Design1080x1920/GuidePanel');
assign('GlitterGalleryPanelController','TC','TitleBase');
assign('GlitterGalleryPanelController','F','TitleBase/Title','Scroll');
assign('GlitterGalleryPanelController','TS','Scroll/Content','Scroll/VScrollBar/Grabber');
assign('GlitterGalleryPanelController','RS','Scroll/VScrollBar');
assign('GlitterCompletionPanel','TC','PictureBase','ReplayBoard','PictureFrame','SaveButton','ReplayButton','ShareButton','SaveFeedback');
assign('GlitterCompletionPanel','C','TimeCard','MaxComboCard','RatingCard','TimeBadge','ComboBadge','RatingBadge','ResultMessage');
assign('GlitterCompletionPanel','BC','CompletionCoins','ContinueButton','CoinAdButton');
assign('GlitterCompletionPanel','TR','CompletionCoinBalance');
for (const [panel, prefix] of [['GlitterHomePanel','CoinBalanceDisplay'],['GlitterCompletionPanel','CompletionCoinBalance']]) {
  assign(panel,'F',prefix+'/Background',prefix+'/AmountClip',prefix+'/AmountClip/Amount');
  assign(panel,'LC',prefix+'/Coin');
}
assign('GlitterSettingsPanel','C','Root/Panel');
assign('GlitterSettingsPanel','TC','Root/Panel/Title');
assign('GlitterSettingsPanel','TR','Root/Panel/Close');
assign('GlitterSettingsPanel','TS','Root/Panel/InnerPanel');
assign('GlitterSettingsPanel','BL','Root/Panel/Exit');
assign('GlitterSettingsPanel','BR','Root/Panel/Continue');
assign('GlitterSkinPickerPanel','C','Root/SkinList');
assign('GlitterSkinPickerPanel','TR','Root/SkinList/Close');
assign('GlitterSkinPickerPanel','BC','Root/SkinList/ComingSoon');
assign('GlitterSkinPickerPanel','F','Root/SkinList/SkinScroll');
assign('GlitterToolPurchasePanel','C','Root/PurchaseCard');
assign('GlitterToolPurchasePanel','TR','Root/CoinBalance','Root/PurchaseCard/Close');
assign('GlitterToolPurchasePanel','TC','Root/PurchaseCard/Title');
assign('GlitterToolPurchasePanel','BL','Root/PurchaseCard/Buy');
assign('GlitterToolPurchasePanel','BR','Root/PurchaseCard/FreeReward');
assign('GlitterToolUnlockedPanel','C','Root/UnlockCard');
assign('GlitterToolUnlockedPanel','TR','Root/UnlockCard/Close');
assign('GlitterToolUnlockedPanel','TC','Root/UnlockCard/Title');
assign('GlitterArtworkDetailPanel','C','Root/ArtworkPanel','Root/Feedback');
assign('GlitterArtworkDetailPanel','C','Root/CloseButton','Root/DownloadButton','Root/ShareButton');
assign('GlitterToolReceiptPanel','C','RewardRays','Icon','Amount');
assign('GlitterToastPanel','BC','');
assign('GlitterFloatingHintPanel','C','CircleBackdrop','Hint','Timer');
assign('GlitterFloatingHintPanel','TR','RewardBadge');
assign('HardLevelIntroduction','C','Card');
assign('Effects','F','ToolCanvasMask');
for (const panel of ['TutorialGuide','IdleZoomGuide']) assign(panel,'C','Design1080x1920','Design1080x1920/GuidePanel');

const allItems = [];
const audit = [];
for (const [name, mappings] of plans) {
  const only=process.argv.find(value=>value.startsWith('--only='));
  if(only&&name!==only.substring(7))continue;
  const hierarchy = JSON.parse(fs.readFileSync(path.join(dir,'hierarchy',name+'.json'),'utf8').replace(/^\uFEFF/,''));
  const asset = hierarchy.result.prefabPath;
  const nodes = new Map(hierarchy.result.nodes.map(n=>[n.gameObjectPath,n]));
  const sizes = new Map();
  function size(p) {
    if (sizes.has(p)) return sizes.get(p);
    const n = nodes.get(p);if(!n)throw new Error(name+': unknown path '+p);
    const parent = n.parentPath == null ? [1080,1920] : size(n.parentPath);
    const value = [parent[0]*(n.anchorMax.x-n.anchorMin.x)+n.sizeDelta.x,parent[1]*(n.anchorMax.y-n.anchorMin.y)+n.sizeDelta.y];
    sizes.set(p,value);return value;
  }
  for (const [requestedPath,mode] of mappings) {
    let p=requestedPath;
    if(!nodes.has(p)){
      const candidates=[...nodes.keys()].filter(candidate=>candidate.endsWith('/'+requestedPath));
      if(candidates.length!==1)throw new Error(name+': ambiguous or unknown target '+requestedPath);
      p=candidates[0];
    }
    const n = nodes.get(p);
    const parent = n.parentPath == null ? [1080,1920] : size(n.parentPath);
    const wh = size(p), [min,max,pivot] = positions[mode];
    const oldPivot = [parent[0]*(n.anchorMin.x+(n.anchorMax.x-n.anchorMin.x)*n.pivot.x)+n.anchoredPosition.x,
      parent[1]*(n.anchorMin.y+(n.anchorMax.y-n.anchorMin.y)*n.pivot.y)+n.anchoredPosition.y];
    const lower = [oldPivot[0]-wh[0]*n.pivot.x*n.localScale.x,oldPivot[1]-wh[1]*n.pivot.y*n.localScale.y];
    const targetPivot = [lower[0]+wh[0]*pivot[0]*n.localScale.x,lower[1]+wh[1]*pivot[1]*n.localScale.y];
    const anchored = [targetPivot[0]-parent[0]*(min[0]+(max[0]-min[0])*pivot[0]),targetPivot[1]-parent[1]*(min[1]+(max[1]-min[1])*pivot[1])];
    const item = {prefabPath:asset,gameObjectPath:p,anchorMinX:min[0],anchorMinY:min[1],anchorMaxX:max[0],anchorMaxY:max[1],pivotX:pivot[0],pivotY:pivot[1],anchoredPosX:anchored[0],anchoredPosY:anchored[1],sizeDeltaX:wh[0]-parent[0]*(max[0]-min[0]),sizeDeltaY:wh[1]-parent[1]*(max[1]-min[1])};
    if([n.anchorMin.x-min[0],n.anchorMin.y-min[1],n.anchorMax.x-max[0],n.anchorMax.y-max[1],n.pivot.x-pivot[0],n.pivot.y-pivot[1]].every(v=>Math.abs(v)<1e-6))continue;
    allItems.push(item);audit.push({asset,path:p,mode,designSize:wh,designLowerLeft:lower});
  }
}
fs.writeFileSync(path.join(dir,'anchor-plan.json'),JSON.stringify(allItems,null,2));
fs.writeFileSync(path.join(dir,'anchor-audit.json'),JSON.stringify(audit,null,2));
console.log(JSON.stringify({assets:new Set(allItems.map(i=>i.prefabPath)).size,nodes:allItems.length}));

async function call(body,dry=false){
  const response=await fetch('http://localhost:8090/skill/prefab_set_transform_batch?expectInstance=GlitterPixel_61B6E2E0'+(dry?'&mode=dryRun&wire=v2':''),{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(body)});
  const value=await response.json();if(!response.ok||(dry?!value.valid||!value.authorization?.allowed:value.status!=='success'||!value.result?.success))throw new Error(JSON.stringify(value));return value;
}
(async()=>{
  if(!process.argv.includes('--apply'))return;
  for(let start=0;start<allItems.length;start+=40){
    const chunk=allItems.slice(start,start+40),body={items:JSON.stringify(chunk)};
    fs.writeFileSync(path.join(dir,`anchors-${start}-dryrun.json`),JSON.stringify(await call(body,true),null,2));
    const result=await call(body);fs.writeFileSync(path.join(dir,`anchors-${start}-result.json`),JSON.stringify(result,null,2));
    const writes=result.result.results.reduce((n,asset)=>n+asset.results.length,0);
    if(writes!==chunk.length||result.result.failCount)throw new Error('Incomplete anchor batch: '+start);
    console.log(JSON.stringify({start,writes,failures:result.result.failCount}));
  }
})().catch(error=>{console.error(error);process.exitCode=1;});
