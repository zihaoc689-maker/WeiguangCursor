'use strict';
const el = id => document.getElementById(id);
WG.names.forEach((name, i) => el('family').add(new Option(name, i)));
const prefs = { ...WG.defaults };
for (const [id,name,unit,min,max,step] of [
  ['size','大小',' px',24,96,1], ['power','亮度','%',5,100,1],
  ['period','周期',' ms',350,2800,10], ['dead','静止区',' px',4,40,1],
  ['speed','速度','%',10,260,5]]) {
  const row = document.createElement('label');
  const title = document.createElement('span'); title.textContent = name;
  const input = document.createElement('input');
  Object.assign(input,{type:'range',id,min,max,step});
  const value = document.createElement('output');
  value.id = id + 'Value'; value.dataset.unit = unit;
  row.append(title,input,value);el('sliders').append(row);
}
function display() {
  for(const [id,x] of Object.entries(prefs)) {
    const c = el(id); if (!c) continue;
    if(typeof x==='boolean') c.checked = x;
    else c.value = x;
    const label = el(id+'Value');
    if(label)label.textContent = x+label.dataset.unit;
  }
}
chrome.storage.local.get('settings', result => {
  Object.assign(prefs,result.settings); display();
});
for(const [id,x] of Object.entries(prefs)) {
  el(id).addEventListener('input', e => {
    const target = e.target;
    prefs[id] = typeof x==='boolean' ? target.checked : typeof x==='number' ? Number(target.value) : target.value;
    display(); chrome.storage.local.set({settings:prefs});
  });
}
el('reset').onclick = () => {
  Object.assign(prefs,WG.defaults); display(); chrome.storage.local.set({settings:prefs});
};
