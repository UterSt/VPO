# Instructions

- Following Playwright test failed.
- Explain why, be concise, respect Playwright best practices.
- Provide a snippet of code with the fix, if possible.

# Test info

- Name: compatibility.spec.cjs >> UI-07 [FR-18 NFR-11] no HTTP errors or console errors in authorized area
- Location: ui\compatibility.spec.cjs:75:1

# Error details

```
Error: [{"method":"GET","path":"/api/v1/cards/due","status":400},{"method":"GET","path":"/api/v1/cards/all","status":400},{"method":"GET","path":"/api/v1/cards/due","status":400},{"method":"GET","path":"/api/v1/cards/all","status":400}]

expect(received).toEqual(expected) // deep equality

- Expected  -  1
+ Received  + 22

- Array []
+ Array [
+   Object {
+     "method": "GET",
+     "path": "/api/v1/cards/due",
+     "status": 400,
+   },
+   Object {
+     "method": "GET",
+     "path": "/api/v1/cards/all",
+     "status": 400,
+   },
+   Object {
+     "method": "GET",
+     "path": "/api/v1/cards/due",
+     "status": 400,
+   },
+   Object {
+     "method": "GET",
+     "path": "/api/v1/cards/all",
+     "status": 400,
+   },
+ ]
```

# Page snapshot

```yaml
- generic [ref=f1e2]:
  - generic [ref=f1e3]:
    - complementary [ref=f1e4]:
      - generic [ref=f1e5]: Wordition
      - navigation [ref=f1e12]:
        - link "Главная" [ref=f1e13] [cursor=pointer]:
          - /url: /
        - link "Карточки" [ref=f1e20] [cursor=pointer]:
          - /url: /cards
        - link "Тексты" [ref=f1e25] [cursor=pointer]:
          - /url: /texts
        - link "Настройки" [ref=f1e30] [cursor=pointer]:
          - /url: /settings
      - generic [ref=f1e35]:
        - generic [ref=f1e36]:
          - paragraph [ref=f1e37]: uib6c9a4276ae047
          - paragraph [ref=f1e38]: uib6c9a4276ae047@example.test
        - button "Выйти" [ref=f1e39] [cursor=pointer]
    - main [ref=f1e44]:
      - generic [ref=f1e45]:
        - generic [ref=f1e46]:
          - heading "Карточки" [level=1] [ref=f1e47]
          - link "Добавить карточку" [ref=f1e48] [cursor=pointer]:
            - /url: /cards/new
        - textbox "Поиск карточек..." [ref=f1e54]
        - generic [ref=f1e55]:
          - tablist [ref=f1e56]:
            - tab "Все 0" [selected] [ref=f1e57] [cursor=pointer]:
              - text: Все
              - generic [ref=f1e58]: "0"
            - tab "Английские 0" [ref=f1e59] [cursor=pointer]:
              - text: Английские
              - generic [ref=f1e60]: "0"
            - tab "Русские 0" [ref=f1e61] [cursor=pointer]:
              - text: Русские
              - generic [ref=f1e62]: "0"
          - tabpanel "Все 0" [ref=f1e63]
  - region "Notifications alt+T"
```

# Test source

```ts
  1  | const { test, expect } = require('@playwright/test');
  2  | const { randomUUID } = require('node:crypto');
  3  | const { AuthPage, TextsPage, CardsPage } = require('./pages.cjs');
  4  | const API='http://127.0.0.1:5099';
  5  | let observed;
  6  | 
  7  | test.beforeEach(async ({ page }) => {
  8  |   observed={ console:[], requests:[], failures:[] };
  9  |   page.on('pageerror', e=>observed.console.push(e.message));
  10 |   page.on('console', e=>{if(e.type()==='error') observed.console.push(e.text());});
  11 |   page.on('response', r=>{if(r.status()>=400) observed.requests.push({method:r.request().method(),path:new URL(r.url()).pathname,status:r.status()});});
  12 |   page.on('requestfailed', r=>observed.failures.push({path:new URL(r.url()).pathname,error:r.failure()?.errorText}));
  13 | });
  14 | test.afterEach(async ({ page }, info) => {
  15 |   await info.attach('network-console.json',{body:JSON.stringify(observed,null,2),contentType:'application/json'});
  16 |   if(!page.isClosed()) await page.screenshot({path:info.outputPath('observed-page.png'),fullPage:true});
  17 | });
  18 | 
  19 | async function account(request) {
  20 |   const login='ui'+randomUUID().replaceAll('-','').slice(0,14);
  21 |   const r=await request.post(API+'/api/v1/auth/register',{data:{login,password:'UiPassword123!',email:{value:login+'@example.test'}}});
  22 |   expect(r.status()).toBe(200);
  23 |   const response=await request.post(API+'/api/v1/auth/login',{data:{login,password:'UiPassword123!'}});
  24 |   expect(response.status()).toBe(200);
  25 |   const token=(await response.text()).replace(/^"|"$/g,'');
  26 |   return {login,headers:{Authorization:'Bearer '+token}};
  27 | }
  28 | async function signedIn(page,request) {
  29 |   const user=await account(request); await new AuthPage(page).signIn(user.login,'UiPassword123!');return user;
  30 | }
  31 | 
  32 | test('UI-01 [FR-06] direct protected URL without authentication',async({page})=>{
  33 |   await page.goto('/cards'); await expect(page).toHaveURL(/\/login$/);await expect(page.locator('#login')).toBeVisible();
  34 | });
  35 | test('UI-02 [FR-01 FR-03] register and login through UI',async({page})=>{
  36 |   const login='reg'+randomUUID().replaceAll('-','').slice(0,13);
  37 |   const auth=new AuthPage(page);await auth.register(login);await auth.signIn(login,'UiPassword123!');
  38 |   expect(await page.evaluate(()=>Boolean(localStorage.getItem('wrd_token')))).toBe(true);
  39 | });
  40 | test('UI-03 [NFR-11] form focus, link, button and favicon',async({page,request})=>{
  41 |   const auth=new AuthPage(page);await auth.open();await auth.login.click();await expect(auth.login).toBeFocused();
  42 |   const button=page.locator('form button[type=submit]'); await expect(button).toBeEnabled();await button.hover();
  43 |   const before=await button.evaluate(e=>getComputedStyle(e).backgroundColor);expect(before).not.toBe('transparent');
  44 |   const favicon=await page.locator('link[rel*=icon]').getAttribute('href');expect(favicon).toBeTruthy();
  45 |   await page.locator('a[href="/register"]').click();await expect(page.locator('#email')).toBeVisible();
  46 |   const icon=await request.get(new URL(favicon,page.url()).href);
  47 |   expect(icon.status()).toBe(200);
  48 |   expect(icon.headers()['content-type']).toMatch(/image\//);
  49 | });
  50 | test('UI-04 [NFR-11] widths and page scale without clipping',async({page,browserName})=>{
  51 |   for(const width of [375,768,1440]) {
  52 |     await page.setViewportSize({width,height:900});await new AuthPage(page).open();
  53 |     for(const zoom of [0.8,1,1.25,2]) {
  54 |       await page.evaluate(z=>document.documentElement.style.zoom=String(z),zoom);
  55 |       const overflow=await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth+1);expect(overflow).toBe(false);
  56 |       await expect(page.locator('#login')).toBeVisible();await expect(page.locator('#password')).toBeVisible();
  57 |     }
  58 |   }
  59 |   // CSS zoom is reported as CSS zoom, never as a manual browser-menu zoom check.
  60 |   if(browserName==='chromium') {
  61 |     const cdp=await page.context().newCDPSession(page);
  62 |     await cdp.send('Emulation.setDeviceMetricsOverride',{width:390,height:844,deviceScaleFactor:1,mobile:true});
  63 |     await page.evaluate(()=>document.documentElement.style.zoom='1');await expect(page.locator('#login')).toBeVisible();
  64 |   }
  65 | });
  66 | test('UI-05 [NFR-11] logo is a home link',async({page,request})=>{
  67 |   await signedIn(page,request);await page.goto('/texts');
  68 |   const logo=page.getByRole('link',{name:/Wordition/i});await expect(logo).toBeVisible();await logo.click();await expect(page).toHaveURL('http://127.0.0.1:4173/');
  69 | });
  70 | test('UI-06 [FR-14 NFR-11] empty text list and navigation',async({page,request})=>{
  71 |   await signedIn(page,request);const texts=new TextsPage(page);await texts.open();await expect(texts.items).toHaveCount(0);
  72 |   await expect(page.locator('h1')).toHaveText(/Тексты|Texts/);
  73 |   await page.locator('a[href="/texts/new"]').click();await expect(page.locator('#title')).toBeVisible();
  74 | });
  75 | test('UI-07 [FR-18 NFR-11] no HTTP errors or console errors in authorized area',async({page,request})=>{
  76 |   await signedIn(page,request);
  77 |   const response=page.waitForResponse(r=>r.url().includes('/api/v1/cards/all'));
  78 |   await page.goto('/cards');await response;await expect(page.locator('h1')).toBeVisible();
> 79 |   expect(observed.requests,JSON.stringify(observed.requests)).toEqual([]);expect(observed.console).toEqual([]);
     |                                                               ^ Error: [{"method":"GET","path":"/api/v1/cards/due","status":400},{"method":"GET","path":"/api/v1/cards/all","status":400},{"method":"GET","path":"/api/v1/cards/due","status":400},{"method":"GET","path":"/api/v1/cards/all","status":400}]
  80 | });
  81 | test('UI-08 [FR-14 NFR-11] short and long titles, fifty real records',async({page,request})=>{
  82 |   const user=await signedIn(page,request);
  83 |   for(let i=0;i<50;i++) {
  84 |     const title=i===0?'A':i===1?'L'.repeat(100):'Reading '+i;
  85 |     const r=await request.post(API+'/api/v1/texts',{headers:user.headers,multipart:{Title:title,Text:'Hello world!',Language:'1',IsPublic:'false'}});
  86 |     expect(r.status()).toBe(201);
  87 |   }
  88 |   const texts=new TextsPage(page);await texts.open();await expect(texts.items).toHaveCount(50);
  89 |   await expect(page.getByText('L'.repeat(100),{exact:true})).toBeVisible();await expect(page.getByText('A',{exact:true})).toBeVisible();
  90 |   expect(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth+1)).toBe(false);
  91 | });
  92 | test('UI-09 [FR-10] create text through UI',async({page,request})=>{
  93 |   await signedIn(page,request);const r=await new TextsPage(page).create('UI reading','Hello world!');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/texts$/);
  94 | });
  95 | test('UI-10 [FR-16] create card through UI',async({page,request})=>{
  96 |   await signedIn(page,request);const r=await new CardsPage(page).create('hello','привет');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/cards$/);
  97 | });
  98 | 
```