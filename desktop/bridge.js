const host=window.chrome.webview;
const globalButton=document.createElement('button');
globalButton.style.cssText='padding:7px 16px;border:1px solid #306955;border-radius:18px;font-size:14px';
document.querySelector('header label').before(globalButton);
let hotkey='';
function globalState(on){
 globalButton.textContent='全局音效 · '+(on?'开':'关')+hotkey;
 globalButton.style.background=on?'#285649':'#fffefa';
 globalButton.style.color=on?'white':'#285649';
 globalButton.setAttribute('aria-pressed',on);
}
globalState(false);
globalButton.title='仅播放按键声音，不保存输入。关闭窗口后在系统托盘运行，右键托盘图标退出。';
globalButton.onclick=()=>{unlock();host.postMessage('toggle')};
let peak=0;
host.addEventListener('message',({data})=>{
 if(data==='hot'){hotkey='  Ctrl+Alt+F8';globalState(false)}
 else if(data==='on'||data==='off')globalState(data==='on');
 else if(data.startsWith('switch:'))choose(Number(data.slice(7)));
 else if(data.startsWith('volume:')){
  slider.value=Number(data.slice(7));
  slider.dispatchEvent(new Event('input'));
 }else if(data[0]==='+'||data[0]==='-'){
  unlock();strike(types[selected],data[0]==='+',data.slice(1));
 }else if(data==='test'){
  const poll=setInterval(()=>{analyser.getByteFrequencyData(bins);peak=Math.max(peak,...bins)},10);
  setTimeout(()=>{clearInterval(poll);host.postMessage('test:'+(peak&&keys.size===37&&types.length===17?'ok':ctx.state+peak))},500);
 }
});
host.postMessage('ready:'+types.map(t=>t.name).join('|'));

function syncTray(){host.postMessage('state:'+selected+':'+slider.value)}
slider.addEventListener('input',syncTray);
new MutationObserver(syncTray).observe(currentSwitch,{childList:true});
syncTray();
