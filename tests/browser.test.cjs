// Invoked by WebIntegrationTest --run on an isolated, inactive Windows desktop.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const { execFileSync } = require('node:child_process');
const logFile = path.resolve(__dirname, '../bin/browser-test.log');
const log = (...args) => fs.appendFileSync(logFile, args.join(' ') + '\n');
const wait = ms => new Promise(resolve => setTimeout(resolve, ms));
const probe = (...args) => execFileSync(path.resolve(__dirname, '../bin/WebIntegrationTest.exe'),
    args, { encoding: 'utf8', windowsHide: true, timeout: 38000 }).trim();

const pageText = '<!doctype html><title>WG-Private-Scroll-QA</title>' +
    '<style>body{margin:0;font:20px Arial}#big{height:6600px;width:3200px}</style>' +
    '<div id="big"><a href="#sample">Link</a> <button>Click me</button> <input placeholder="Text"> Plain text<br>' +
    '<div id="nested" style="width:212px;height:96px;overflow:auto"><div style="width:1200px;height:1000px">abcdef</div></div>Page</div>' +
    '<script>window.events=[];addEventListener("wheel",e=>events.push([e.deltaX,e.deltaY,e.shiftKey,e.ctrlKey]))</script>';

async function verify(chromium, name, executablePath) {
    const browser = await chromium.launch({
        executablePath, headless: false, timeout: 15000,
        args: ['--disable-extensions', '--disable-background-networking', '--no-first-run',
               '--disable-features=CalculateNativeWinOcclusion','--window-size=1080,750','--window-position=22,20']
    });
    try {
        const context = await browser.newContext({viewport:null});
        const p = await context.newPage();
        await p.setContent(pageText);
        await p.bringToFront();
        await wait(500);
        log(name, browser.version());
        probe('preflight');
        await wait(350);
        const first = await p.evaluate(()=>events[0]);
        assert(first && !first[2] && !first[3], 'Preflight failed or modifier key held');
        const points = await p.evaluate(()=>[...document.querySelectorAll('a,button,input')].flatMap(el=>{
            const r = el.getBoundingClientRect();
            return [r.left+r.width/2,r.top+r.height/2].map(x=>String(Math.round(x*devicePixelRatio)));
        }));
        for(const test of ['flow','exit','deny','nested','horizontal','scope']) {
            await p.evaluate(()=>{
                scrollTo(0,0);document.querySelector('#nested').scrollTo(0,0);
                events=[];window.middle=0;window.onmousedown=e=>{if(e.button===1)window.middle++;};
            });
            await wait(300);
            log('CASE',test);
            log(probe(test,...(test==='deny'?[...points,'700','-51']:[])));
            await wait(310);
            const a = await p.evaluate(()=>({
                total: events.length, x: scrollX, y: scrollY, middle:window.middle,
                inner: document.querySelector('#nested').scrollTop,
                up: events.some(e=>e[1]<0), down: events.some(e=>e[1]>0)
            }));
            log(JSON.stringify(a));
            assert.equal(a.middle,0);
            if(test==='flow')assert(a.up&&a.down&&a.y>12);
            if(test==='nested')assert(a.inner>15&&a.y===0);
            if(test==='horizontal')assert(a.x>20&&a.y===0);
            if(test==='deny'||test==='scope')assert.equal(a.total,0);
        }
        await context.close();
    } finally {await browser.close();}
}

(async()=>{
    if(process.argv[2]!=='--test')throw Error('Use WebIntegrationTest.exe --run followed by the path to node.exe');
    fs.writeFileSync(logFile,'');
    const {chromium}=require('playwright-core');
    await verify(chromium,'Chrome',process.env.WEIGUANG_CHROME||'C:/Program Files/Google/Chrome/Application/chrome.exe');
    await verify(chromium,'Edge',process.env.WEIGUANG_EDGE||'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe');
    log('PASS Chrome and Edge with extensions disabled');
})().catch(e=>{log(e.stack,e.stdout||'');process.exitCode=1;});
