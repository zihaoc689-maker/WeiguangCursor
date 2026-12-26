// Optional integration matrix. Run PanTest then unpack bin/scroll.zip to bin/web.
// node tests/scroll.test.cjs [path-to-Chromium] [--fixture]
const {chromium}=require('playwright-core');
const http=require('node:http'), path=require('node:path'),fs=require('node:fs');
const assert=require('node:assert/strict');
const web=path.resolve('bin/web');
const fixture=process.argv.includes('--fixture');
const executablePath=process.argv.slice(2).find(a=>!a.startsWith('--')) || chromium.executablePath();
const profile=fs.mkdtempSync(path.resolve('bin/scroll-test-'));
const doc='<!doctype html><meta charset=utf-8><style>body{margin:0;background:#eaf1f9;font:20px Arial}#parent{height:2600px}#inner{height:190px;width:200px;overflow:auto;background:#adf}#large{width:600px;height:1000px;background:linear-gradient(#adf,#edd)}a,input,button{margin:10px}</style><div id="parent"><a id="link" href="#safe">link</a><input id="edit"><button id="button">button</button><div id="inner"><div id="large"></div></div></div>';
const server=http.createServer((req,res)=>{res.setHeader('Content-Type','text/html; charset=utf-8');res.end(req.url==='/small'?'<!doctype html><p>short</p>':doc)});
server.listen(0,'127.0.0.1',async()=>{
  let ctx;
  try {
    ctx=await chromium.launchPersistentContext(profile,{executablePath,headless:true,
      args:fixture?[]:['--disable-extensions-except='+web,'--load-extension='+web],
      viewport:{width:800,height:560}});
    const page=ctx.pages()[0];
    const origin='http://127.0.0.1:'+server.address().port;
    const errors=[]; page.on('pageerror',e=>errors.push(String(e)));
    if(fixture)await page.addInitScript({content:['marks.js','scroll.js'].map(f=>fs.readFileSync(path.join(web,f),'utf8')).join('\n')});
    await page.goto(origin);
    const middle=()=>page.mouse.click(455,250,{button:'middle'});
    const active=()=>page.evaluate(()=>!!document.querySelector('html>div[aria-hidden=true]'));
    const tick=(ms=120)=>page.waitForTimeout(ms);
    const y=()=>page.evaluate(()=>window.scrollY);
    const esc=()=>page.keyboard.press('Escape');
    const top=()=>page.evaluate(()=>scrollTo(0,0));
    await tick();await middle();await tick();
    assert(await active(),'The adapter did not load. '+errors);
    console.log('Loaded',fixture?'page fixture':'MV3 unpacked',await ctx.browser()?.version());
    await page.mouse.move(455,255);await tick();assert.equal(await y(),0);
    await page.mouse.move(455,355);await tick(300);const down=await y();assert(down>40,'moving down '+down);
    await page.screenshot({path:'bin/web-down.png'});
    await page.mouse.move(455,165);await tick(270);assert(await y()<down-15,'moving up');
    await esc();assert(!await active(),'escape');await top();
    await middle();await middle();assert(!await active(),'second click');
    await middle();await page.mouse.wheel(0,10);await tick();assert(!await active(),'wheel');await top();
    await page.mouse.move(450,250);await page.mouse.down({button:'middle'});
    await page.mouse.move(450,390);await tick(240);await page.mouse.up({button:'middle'});
    assert(!await active(),'release after drag');await top();
    for(const id of ['link','edit','button','large']){
      const prevented=await page.evaluate(id=>!document.getElementById(id).dispatchEvent(new MouseEvent('mousedown',
        {button:1,cancelable:true,bubbles:true,clientX:100,clientY:100})),id);
      assert.equal(prevented,id==='large','target '+id);
    }
    await page.mouse.move(156,185);await tick(300);
    const distance=await page.locator('#inner').evaluate(e=>[e.scrollTop,e.scrollLeft]);
    assert(distance[0]>5&&distance[1]>5,'inside scroll '+distance);assert.equal(await y(),0);
    await esc();await page.keyboard.down('Control');await middle();await page.keyboard.up('Control');assert(!await active(),'modifier');
    await page.goto(origin+'/small');await middle();assert(!await active(),'no overflow');
    assert.deepEqual(errors,[]);console.log('PASS scroll, release, direction, links, controls, nested axes, cancellation');
  } catch(e) {console.error(e.message);process.exitCode=1;}
  finally {if(ctx)await ctx.close();server.close();}
});
