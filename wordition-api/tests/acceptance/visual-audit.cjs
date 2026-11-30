const { chromium, firefox, webkit, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');
const { spawn } = require('node:child_process');
const { randomUUID } = require('node:crypto');
const output=path.resolve(__dirname,'../../docs/lab4/evidence/visual');fs.mkdirSync(output,{recursive:true});
const url='http://127.0.0.1:4173';
async function run(){
  let server;
  try {await fetch(url+'/login');} catch {
    server=spawn(process.execPath,[path.resolve(__dirname,'../../../wordition-ui/node_modules/vite/bin/vite.js'),'--config','vite.lab.mjs'],{cwd:__dirname,env:{...process.env,VITE_API_URL:url},windowsHide:true,stdio:'ignore'});
    await expect.poll(async()=>{try{return(await fetch(url+'/login')).status;}catch{return 0;}},{timeout:30000}).toBe(200);
  }
  const rows=[];
  try{
    for(const [name,type] of Object.entries({Chromium:chromium,Firefox:firefox,WebKit:webkit})){
      const browser=await type.launch();
      try{
        const context=await browser.newContext({viewport:{width:1440,height:1000}});const page=await context.newPage();
        await page.goto(url+'/login');
        const button=page.locator('form button[type=submit]');await expect(button).toBeVisible();
        const original=await button.evaluate(e=>getComputedStyle(e).opacity);await button.hover();
        await expect.poll(()=>button.evaluate(e=>getComputedStyle(e).opacity)).not.toBe(original);
        const hovered=await button.evaluate(e=>getComputedStyle(e).opacity);
        await page.locator('label[for=login]').click();await expect(page.locator('#login')).toBeFocused();
        const fields=await page.locator('form input').evaluateAll(es=>es.map(e=>{const b=e.getBoundingClientRect();return{x:b.x,width:b.width,height:b.height};}));
        const aligned=Math.abs(fields[0].x-fields[1].x)<1&&Math.abs(fields[0].width-fields[1].width)<1;
        await page.screenshot({path:path.join(output,name+'-form.png'),fullPage:true,animations:'disabled'});
        const login='visual'+randomUUID().replaceAll('-','').slice(0,12);
        const registered=await context.request.post('http://127.0.0.1:5099/api/v1/auth/register',{data:{login,password:'UiPassword123!',email:{value:login+'@example.test'}}});
        expect(registered.status()).toBe(200);
        await page.locator('#login').fill(login);await page.locator('#password').fill('UiPassword123!');await button.click();
        await expect(page).toHaveURL(url+'/');
        const stats=page.locator('div.bg-card.rounded-xl.border.p-5');await expect(stats).toHaveCount(3);
        const boxes=await stats.evaluateAll(es=>es.map(e=>{const b=e.getBoundingClientRect();return{x:b.x,y:b.y,width:b.width,height:b.height};}));
        const gridAligned=Math.max(...boxes.map(b=>b.y))-Math.min(...boxes.map(b=>b.y))<1;
        await page.screenshot({path:path.join(output,name+'-dashboard.png'),fullPage:true,animations:'disabled'});
        rows.push({browser:name,hover:{property:'opacity',before:original,after:hovered,changed:original!==hovered},label_focus:true,fields_aligned:aligned,dashboard_grid_aligned:gridAligned,fields,boxes});
        await context.close();
      }finally{await browser.close();}
    }
    fs.writeFileSync(path.join(output,'results.json'),JSON.stringify({recorded:new Date().toISOString(),rows,note:'Real computed styles and bounding boxes; no fixed sleeps. SVG icons only, no photo text-wrapping fixture.'},null,2));
    console.log('Visual geometry and hover checks completed in 3 browsers.');
  }finally{if(server)server.kill();}
}
run().catch(e=>{console.error(e.message);process.exitCode=1;});
