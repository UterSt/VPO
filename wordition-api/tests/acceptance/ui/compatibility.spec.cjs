const { test, expect } = require('@playwright/test');
const { randomUUID } = require('node:crypto');
const { AuthPage, TextsPage, CardsPage } = require('./pages.cjs');
const API='http://127.0.0.1:5099';
let observed;

test.beforeEach(async ({ page }) => {
  observed={ console:[], requests:[], failures:[] };
  page.on('pageerror', e=>observed.console.push(e.message));
  page.on('console', e=>{if(e.type()==='error') observed.console.push(e.text());});
  page.on('response', r=>{if(r.status()>=400) observed.requests.push({method:r.request().method(),path:new URL(r.url()).pathname,status:r.status()});});
  page.on('requestfailed', r=>observed.failures.push({path:new URL(r.url()).pathname,error:r.failure()?.errorText}));
});
test.afterEach(async ({ page }, info) => {
  await info.attach('network-console.json',{body:JSON.stringify(observed,null,2),contentType:'application/json'});
  if(!page.isClosed()) await page.screenshot({path:info.outputPath('observed-page.png'),fullPage:true});
});

async function account(request) {
  const login='ui'+randomUUID().replaceAll('-','').slice(0,14);
  const r=await request.post(API+'/api/v1/auth/register',{data:{login,password:'UiPassword123!',email:{value:login+'@example.test'}}});
  expect(r.status()).toBe(200);
  const response=await request.post(API+'/api/v1/auth/login',{data:{login,password:'UiPassword123!'}});
  expect(response.status()).toBe(200);
  const token=(await response.text()).replace(/^"|"$/g,'');
  return {login,headers:{Authorization:'Bearer '+token}};
}
async function signedIn(page,request) {
  const user=await account(request); await new AuthPage(page).signIn(user.login,'UiPassword123!');return user;
}

test('UI-01 [FR-06] direct protected URL without authentication',async({page})=>{
  await page.goto('/cards'); await expect(page).toHaveURL(/\/login$/);await expect(page.locator('#login')).toBeVisible();
});
test('UI-02 [FR-01 FR-03] register and login through UI',async({page})=>{
  const login='reg'+randomUUID().replaceAll('-','').slice(0,13);
  const auth=new AuthPage(page);await auth.register(login);await auth.signIn(login,'UiPassword123!');
  expect(await page.evaluate(()=>Boolean(localStorage.getItem('wrd_token')))).toBe(true);
});
test('UI-03 [NFR-11] form focus, link, button and favicon',async({page,request})=>{
  const auth=new AuthPage(page);await auth.open();await auth.login.click();await expect(auth.login).toBeFocused();
  const button=page.locator('form button[type=submit]'); await expect(button).toBeEnabled();await button.hover();
  const before=await button.evaluate(e=>getComputedStyle(e).backgroundColor);expect(before).not.toBe('transparent');
  const favicon=await page.locator('link[rel*=icon]').getAttribute('href');expect(favicon).toBeTruthy();
  await page.locator('a[href="/register"]').click();await expect(page.locator('#email')).toBeVisible();
  const icon=await request.get(new URL(favicon,page.url()).href);
  expect(icon.status()).toBe(200);
  expect(icon.headers()['content-type']).toMatch(/image\//);
});
test('UI-04 [NFR-11] widths and page scale without clipping',async({page,browserName})=>{
  for(const width of [375,768,1440]) {
    await page.setViewportSize({width,height:900});await new AuthPage(page).open();
    for(const zoom of [0.8,1,1.25,2]) {
      await page.evaluate(z=>document.documentElement.style.zoom=String(z),zoom);
      const overflow=await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth+1);expect(overflow).toBe(false);
      await expect(page.locator('#login')).toBeVisible();await expect(page.locator('#password')).toBeVisible();
    }
  }
  // CSS zoom is reported as CSS zoom, never as a manual browser-menu zoom check.
  if(browserName==='chromium') {
    const cdp=await page.context().newCDPSession(page);
    await cdp.send('Emulation.setDeviceMetricsOverride',{width:390,height:844,deviceScaleFactor:1,mobile:true});
    await page.evaluate(()=>document.documentElement.style.zoom='1');await expect(page.locator('#login')).toBeVisible();
  }
});
test('UI-05 [NFR-11] logo is a home link',async({page,request})=>{
  await signedIn(page,request);await page.goto('/texts');
  const logo=page.getByRole('link',{name:/Wordition/i});await expect(logo).toBeVisible();await logo.click();await expect(page).toHaveURL('http://127.0.0.1:4173/');
});
test('UI-06 [FR-14 NFR-11] empty text list and navigation',async({page,request})=>{
  await signedIn(page,request);const texts=new TextsPage(page);await texts.open();await expect(texts.items).toHaveCount(0);
  await expect(page.locator('h1')).toHaveText(/Тексты|Texts/);
  await page.locator('a[href="/texts/new"]').click();await expect(page.locator('#title')).toBeVisible();
});
test('UI-07 [FR-18 NFR-11] no HTTP errors or console errors in authorized area',async({page,request})=>{
  await signedIn(page,request);
  const response=page.waitForResponse(r=>r.url().includes('/api/v1/cards/all'));
  await page.goto('/cards');await response;await expect(page.locator('h1')).toBeVisible();
  expect(observed.requests,JSON.stringify(observed.requests)).toEqual([]);expect(observed.console).toEqual([]);
});
test('UI-08 [FR-14 NFR-11] short and long titles, fifty real records',async({page,request})=>{
  const user=await signedIn(page,request);
  for(let i=0;i<50;i++) {
    const title=i===0?'A':i===1?'L'.repeat(100):'Reading '+i;
    const r=await request.post(API+'/api/v1/texts',{headers:user.headers,multipart:{Title:title,Text:'Hello world!',Language:'1',IsPublic:'false'}});
    expect(r.status()).toBe(201);
  }
  const texts=new TextsPage(page);await texts.open();await expect(texts.items).toHaveCount(50);
  await expect(page.getByText('L'.repeat(100),{exact:true})).toBeVisible();await expect(page.getByText('A',{exact:true})).toBeVisible();
  expect(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth+1)).toBe(false);
});
test('UI-09 [FR-10] create text through UI',async({page,request})=>{
  await signedIn(page,request);const r=await new TextsPage(page).create('UI reading','Hello world!');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/texts$/);
});
test('UI-10 [FR-16] create card through UI',async({page,request})=>{
  await signedIn(page,request);const r=await new CardsPage(page).create('hello','привет');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/cards$/);
});
