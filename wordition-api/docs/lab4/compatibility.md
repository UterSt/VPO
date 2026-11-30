# Вёрстка и таблица совместимости

Проверены настоящий клиент React/Vite из соседнего `wordition-ui`, API и БД. Клиент взят из репозитория, указанного в README. Тестовый Vite proxy обслуживает /api на том же origin, не переписывает маршруты/тела запросов и не исправляет функциональные дефекты клиента. Production CORS не изменялся; отдельный cross-origin сценарий не считается проверенным.

Браузеры: Chromium, Firefox, Playwright WebKit; последний **не является фирменным Safari**. Мобильный проект использует Pixel 7, touch/mobile viewport; дополнительно выполняется Emulation.setDeviceMetricsOverride через Chrome DevTools Protocol. Проверка масштаба выполняется CSS zoom 80/100/125/200%, а не ручным меню масштабирования браузера. Network/Console собираются browser events; открытие панелей DevTools вручную не заявляется.

На страницах нет фотографий с обтеканием текста: используются SVG-иконки. Обтекание изображения-фотографии — N/A с этим основанием. Проверены общие границы форм, отсутствие горизонтального переполнения, фокус, видимость, кнопки/ссылки/hover, favicon, логотип, пустые списки и 50 реальных записей с Title длиной 1 и 100.

| Проверка | Chromium | Firefox | WebKit | Mobile-Chromium |
|---|---|---|---|---|
| UI-01 direct protected URL without authentication | passed | passed | passed | passed |
| UI-02 register and login through UI | passed | passed | passed | passed |
| UI-03 form focus, link, button and favicon | failed | failed | failed | failed |
| UI-04 widths and page scale without clipping | passed | passed | passed | passed |
| UI-05 logo is a home link | failed | failed | failed | failed |
| UI-06 empty text list and navigation | passed | passed | passed | passed |
| UI-07 no HTTP errors or console errors in authorized area | failed | failed | failed | failed |
| UI-08 short and long titles, fifty real records | passed | passed | passed | passed |
| UI-09 create text through UI | failed | failed | failed | failed |
| UI-10 create card through UI | failed | failed | failed | failed |

## Доказательства и ограничения

Выполнено 40 вариантов: passed=20, failed=20.
HTML: [evidence/ui/report/index.html](evidence/ui/report/index.html). JSON: [evidence/ui/results.json](evidence/ui/results.json). В `artifacts/` сохранены observed-page.png; при отказе Playwright дополнительно сохраняет test-failed-1.png. Network/Console доступны как вложения network-console.json в HTML и JSON Playwright; отдельные дубли файлов не хранятся. Трассы отключены, чтобы не экспортировать токены/Authorization/cookie.

## Отказы

### UI-03 / Chromium

```text
Error: [2mexpect([22m[31mreceived[39m[2m).[22mtoMatch[2m([22m[32mexpected[39m[2m)[22m

Expected pattern: [32m/image\//[39m
Received string:  [31m"text/html"[39m

  46 |   const icon=await request.get(new URL(favicon,page.url()).href);
  47 |   expect(icon.status()).toBe(200);
> 48 |   expect(icon.headers()['content-type']).toMatch(/image\//);
     |                                          ^
  49 | });
  50 | test('UI-04 [NFR-11] widths and page scale without clipping',async({page,browserName})=>{
  51 |   for(const width of [375,768,1440]) {
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:48:42
```

### UI-03 / Firefox

```text
Error: [2mexpect([22m[31mreceived[39m[2m).[22mtoMatch[2m([22m[32mexpected[39m[2m)[22m

Expected pattern: [32m/image\//[39m
Received string:  [31m"text/html"[39m

  46 |   const icon=await request.get(new URL(favicon,page.url()).href);
  47 |   expect(icon.status()).toBe(200);
> 48 |   expect(icon.headers()['content-type']).toMatch(/image\//);
     |                                          ^
  49 | });
  50 | test('UI-04 [NFR-11] widths and page scale without clipping',async({page,browserName})=>{
  51 |   for(const width of [375,768,1440]) {
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:48:42
```

### UI-03 / WebKit

```text
Error: [2mexpect([22m[31mreceived[39m[2m).[22mtoMatch[2m([22m[32mexpected[39m[2m)[22m

Expected pattern: [32m/image\//[39m
Received string:  [31m"text/html"[39m

  46 |   const icon=await request.get(new URL(favicon,page.url()).href);
  47 |   expect(icon.status()).toBe(200);
> 48 |   expect(icon.headers()['content-type']).toMatch(/image\//);
     |                                          ^
  49 | });
  50 | test('UI-04 [NFR-11] widths and page scale without clipping',async({page,browserName})=>{
  51 |   for(const width of [375,768,1440]) {
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:48:42
```

### UI-03 / Mobile-Chromium

```text
Error: [2mexpect([22m[31mreceived[39m[2m).[22mtoMatch[2m([22m[32mexpected[39m[2m)[22m

Expected pattern: [32m/image\//[39m
Received string:  [31m"text/html"[39m

  46 |   const icon=await request.get(new URL(favicon,page.url()).href);
  47 |   expect(icon.status()).toBe(200);
> 48 |   expect(icon.headers()['content-type']).toMatch(/image\//);
     |                                          ^
  49 | });
  50 | test('UI-04 [NFR-11] widths and page scale without clipping',async({page,browserName})=>{
  51 |   for(const width of [375,768,1440]) {
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:48:42
```

### UI-05 / Chromium

```text
Error: [2mexpect([22m[31mlocator[39m[2m).[22mtoBeVisible[2m([22m[2m)[22m failed

Locator: getByRole('link', { name: /Wordition/i })
Expected: visible
Timeout: 7000ms
Error: element(s) not found

Call log:
[2m  - Expect "toBeVisible" getByRole('link', { name: /Wordition/i }) with timeout 7000ms[22m
[2m  - waiting for getByRole('link', { name: /Wordition/i })[22m


  66 | test('UI-05 [NFR-11] logo is a home link',async({page,request})=>{
  67 |   await signedIn(page,request);await page.goto('/texts');
> 68 |   const logo=page.getByRole('link',{name:/Wordition/i});await expect(logo).toBeVisible();await logo.click();await expect(page).toHaveURL('http://127.0.0.1:4173/');
     |                                                                            ^
  69 | });
  70 | test('UI-06 [FR-14 NFR-11] empty text list and navigation',async({page,request})=>{
  71 |   await signedIn(page,request);const texts=new TextsPage(page);await texts.open();await expect(texts.items).toHaveCount(0);
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:68:76
```

### UI-05 / Firefox

```text
Error: [2mexpect([22m[31mlocator[39m[2m).[22mtoBeVisible[2m([22m[2m)[22m failed

Locator: getByRole('link', { name: /Wordition/i })
Expected: visible
Timeout: 7000ms
Error: element(s) not found

Call log:
[2m  - Expect "toBeVisible" getByRole('link', { name: /Wordition/i }) with timeout 7000ms[22m
[2m  - waiting for getByRole('link', { name: /Wordition/i })[22m


  66 | test('UI-05 [NFR-11] logo is a home link',async({page,request})=>{
  67 |   await signedIn(page,request);await page.goto('/texts');
> 68 |   const logo=page.getByRole('link',{name:/Wordition/i});await expect(logo).toBeVisible();await logo.click();await expect(page).toHaveURL('http://127.0.0.1:4173/');
     |                                                                            ^
  69 | });
  70 | test('UI-06 [FR-14 NFR-11] empty text list and navigation',async({page,request})=>{
  71 |   await signedIn(page,request);const texts=new TextsPage(page);await texts.open();await expect(texts.items).toHaveCount(0);
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:68:76
```

### UI-05 / WebKit

```text
Error: [2mexpect([22m[31mlocator[39m[2m).[22mtoBeVisible[2m([22m[2m)[22m failed

Locator: getByRole('link', { name: /Wordition/i })
Expected: visible
Timeout: 7000ms
Error: element(s) not found

Call log:
[2m  - Expect "toBeVisible" getByRole('link', { name: /Wordition/i }) with timeout 7000ms[22m
[2m  - waiting for getByRole('link', { name: /Wordition/i })[22m


  66 | test('UI-05 [NFR-11] logo is a home link',async({page,request})=>{
  67 |   await signedIn(page,request);await page.goto('/texts');
> 68 |   const logo=page.getByRole('link',{name:/Wordition/i});await expect(logo).toBeVisible();await logo.click();await expect(page).toHaveURL('http://127.0.0.1:4173/');
     |                                                                            ^
  69 | });
  70 | test('UI-06 [FR-14 NFR-11] empty text list and navigation',async({page,request})=>{
  71 |   await signedIn(page,request);const texts=new TextsPage(page);await texts.open();await expect(texts.items).toHaveCount(0);
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:68:76
```

### UI-05 / Mobile-Chromium

```text
Error: [2mexpect([22m[31mlocator[39m[2m).[22mtoBeVisible[2m([22m[2m)[22m failed

Locator: getByRole('link', { name: /Wordition/i })
Expected: visible
Timeout: 7000ms
Error: element(s) not found

Call log:
[2m  - Expect "toBeVisible" getByRole('link', { name: /Wordition/i }) with timeout 7000ms[22m
[2m  - waiting for getByRole('link', { name: /Wordition/i })[22m


  66 | test('UI-05 [NFR-11] logo is a home link',async({page,request})=>{
  67 |   await signedIn(page,request);await page.goto('/texts');
> 68 |   const logo=page.getByRole('link',{name:/Wordition/i});await expect(logo).toBeVisible();await logo.click();await expect(page).toHaveURL('http://127.0.0.1:4173/');
     |                                                                            ^
  69 | });
  70 | test('UI-06 [FR-14 NFR-11] empty text list and navigation',async({page,request})=>{
  71 |   await signedIn(page,request);const texts=new TextsPage(page);await texts.open();await expect(texts.items).toHaveCount(0);
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:68:76
```

### UI-07 / Chromium

```text
Error: [{"method":"GET","path":"/api/v1/cards/all","status":400},{"method":"GET","path":"/api/v1/cards/due","status":400}]

[2mexpect([22m[31mreceived[39m[2m).[22mtoEqual[2m([22m[32mexpected[39m[2m) // deep equality[22m

[32m- Expected  -  1[39m
[31m+ Received  + 12[39m

[32m- Array [][39m
[31m+ Array [[39m
[31m+   Object {[39m
[31m+     "method": "GET",[39m
[31m+     "path": "/api/v1/cards/all",[39m
[31m+     "status": 400,[39m
[31m+   },[39m
[31m+   Object {[39m
[31m+     "method": "GET",[39m
[31m+     "path": "/api/v1/cards/due",[39m
[31m+     "status": 400,[39m
[31m+   },[39m
[31m+ ][39m

  77 |   const response=page.waitForResponse(r=>r.url().includes('/api/v1/cards/all'));
  78 |   await page.goto('/cards');await response;await expect(page.locator('h1')).toBeVisible();
> 79 |   expect(observed.requests,JSON.stringify(observed.requests)).toEqual([]);expect(observed.console).toEqual([]);
     |                                                               ^
  80 | });
  81 | test('UI-08 [FR-14 NFR-11] short and long titles, fifty real records',async({page,request})=>{
  82 |   const user=await signedIn(page,request);
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:79:63
```

### UI-07 / Firefox

```text
Error: [{"method":"GET","path":"/api/v1/cards/due","status":400},{"method":"GET","path":"/api/v1/cards/all","status":400},{"method":"GET","path":"/api/v1/cards/due","status":400},{"method":"GET","path":"/api/v1/cards/all","status":400}]

[2mexpect([22m[31mreceived[39m[2m).[22mtoEqual[2m([22m[32mexpected[39m[2m) // deep equality[22m

[32m- Expected  -  1[39m
[31m+ Received  + 22[39m

[32m- Array [][39m
[31m+ Array [[39m
[31m+   Object {[39m
[31m+     "method": "GET",[39m
[31m+     "path": "/api/v1/cards/due",[39m
[31m+     "status": 400,[39m
[31m+   },[39m
[31m+   Object {[39m
[31m+     "method": "GET",[39m
[31m+     "path": "/api/v1/cards/all",[39m
[31m+     "status": 400,[39m
[31m+   },[39m
[31m+   Object {[39m
[31m+     "method": "GET",[39m
[31m+     "path": "/api/v1/cards/due",[39m
[31m+     "status": 400,[39m
[31m+   },[39m
[31m+   Object {[39m
[31m+     "method": "GET",[39m
[31m+     "path": "/api/v1/cards/all",[39m
[31m+     "status": 400,[39m
[31m+   },[39m
[31m+ ][39m

  77 |   const response=page.waitForResponse(r=>r.url().includes('/api/v1/cards/all'));
  78 |   await page.goto('/cards');await response;await expect(page.locator('h1')).toBeVisible();
> 79 |   expect(observed.requests,JSON.stringify(observed.requests)).toEqual([]);expect(observed.console).toEqual([]);
     |                                                               ^
  80 | });
  81 | test('UI-08 [FR-14 NFR-11] short and long titles, fifty real records',async({page,request})=>{
  82 |   const user=await signedIn(page,request);
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:79:63
```

### UI-07 / WebKit

```text
Error: [{"method":"GET","path":"/api/v1/cards/all","status":400},{"method":"GET","path":"/api/v1/cards/due","status":400}]

[2mexpect([22m[31mreceived[39m[2m).[22mtoEqual[2m([22m[32mexpected[39m[2m) // deep equality[22m

[32m- Expected  -  1[39m
[31m+ Received  + 12[39m

[32m- Array [][39m
[31m+ Array [[39m
[31m+   Object {[39m
[31m+     "method": "GET",[39m
[31m+     "path": "/api/v1/cards/all",[39m
[31m+     "status": 400,[39m
[31m+   },[39m
[31m+   Object {[39m
[31m+     "method": "GET",[39m
[31m+     "path": "/api/v1/cards/due",[39m
[31m+     "status": 400,[39m
[31m+   },[39m
[31m+ ][39m

  77 |   const response=page.waitForResponse(r=>r.url().includes('/api/v1/cards/all'));
  78 |   await page.goto('/cards');await response;await expect(page.locator('h1')).toBeVisible();
> 79 |   expect(observed.requests,JSON.stringify(observed.requests)).toEqual([]);expect(observed.console).toEqual([]);
     |                                                               ^
  80 | });
  81 | test('UI-08 [FR-14 NFR-11] short and long titles, fifty real records',async({page,request})=>{
  82 |   const user=await signedIn(page,request);
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:79:63
```

### UI-07 / Mobile-Chromium

```text
Error: [{"method":"GET","path":"/api/v1/cards/due","status":400},{"method":"GET","path":"/api/v1/cards/all","status":400},{"method":"GET","path":"/api/v1/cards/all","status":400},{"method":"GET","path":"/api/v1/cards/due","status":400}]

[2mexpect([22m[31mreceived[39m[2m).[22mtoEqual[2m([22m[32mexpected[39m[2m) // deep equality[22m

[32m- Expected  -  1[39m
[31m+ Received  + 22[39m

[32m- Array [][39m
[31m+ Array [[39m
[31m+   Object {[39m
[31m+     "method": "GET",[39m
[31m+     "path": "/api/v1/cards/due",[39m
[31m+     "status": 400,[39m
[31m+   },[39m
[31m+   Object {[39m
[31m+     "method": "GET",[39m
[31m+     "path": "/api/v1/cards/all",[39m
[31m+     "status": 400,[39m
[31m+   },[39m
[31m+   Object {[39m
[31m+     "method": "GET",[39m
[31m+     "path": "/api/v1/cards/all",[39m
[31m+     "status": 400,[39m
[31m+   },[39m
[31m+   Object {[39m
[31m+     "method": "GET",[39m
[31m+     "path": "/api/v1/cards/due",[39m
[31m+     "status": 400,[39m
[31m+   },[39m
[31m+ ][39m

  77 |   const response=page.waitForResponse(r=>r.url().includes('/api/v1/cards/all'));
  78 |   await page.goto('/cards');await response;await expect(page.locator('h1')).toBeVisible();
> 79 |   expect(observed.requests,JSON.stringify(observed.requests)).toEqual([]);expect(observed.console).toEqual([]);
     |                                                               ^
  80 | });
  81 | test('UI-08 [FR-14 NFR-11] short and long titles, fifty real records',async({page,request})=>{
  82 |   const user=await signedIn(page,request);
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:79:63
```

### UI-09 / Chromium

```text
Error: [2mexpect([22m[31mreceived[39m[2m).[22mtoBe[2m([22m[32mexpected[39m[2m) // Object.is equality[22m

Expected: [32m201[39m
Received: [31m400[39m

  91 | });
  92 | test('UI-09 [FR-10] create text through UI',async({page,request})=>{
> 93 |   await signedIn(page,request);const r=await new TextsPage(page).create('UI reading','Hello world!');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/texts$/);
     |                                                                                                                         ^
  94 | });
  95 | test('UI-10 [FR-16] create card through UI',async({page,request})=>{
  96 |   await signedIn(page,request);const r=await new CardsPage(page).create('hello','привет');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/cards$/);
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:93:121
```

### UI-09 / Firefox

```text
Error: [2mexpect([22m[31mreceived[39m[2m).[22mtoBe[2m([22m[32mexpected[39m[2m) // Object.is equality[22m

Expected: [32m201[39m
Received: [31m400[39m

  91 | });
  92 | test('UI-09 [FR-10] create text through UI',async({page,request})=>{
> 93 |   await signedIn(page,request);const r=await new TextsPage(page).create('UI reading','Hello world!');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/texts$/);
     |                                                                                                                         ^
  94 | });
  95 | test('UI-10 [FR-16] create card through UI',async({page,request})=>{
  96 |   await signedIn(page,request);const r=await new CardsPage(page).create('hello','привет');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/cards$/);
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:93:121
```

### UI-09 / WebKit

```text
Error: [2mexpect([22m[31mreceived[39m[2m).[22mtoBe[2m([22m[32mexpected[39m[2m) // Object.is equality[22m

Expected: [32m201[39m
Received: [31m400[39m

  91 | });
  92 | test('UI-09 [FR-10] create text through UI',async({page,request})=>{
> 93 |   await signedIn(page,request);const r=await new TextsPage(page).create('UI reading','Hello world!');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/texts$/);
     |                                                                                                                         ^
  94 | });
  95 | test('UI-10 [FR-16] create card through UI',async({page,request})=>{
  96 |   await signedIn(page,request);const r=await new CardsPage(page).create('hello','привет');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/cards$/);
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:93:121
```

### UI-09 / Mobile-Chromium

```text
Error: [2mexpect([22m[31mreceived[39m[2m).[22mtoBe[2m([22m[32mexpected[39m[2m) // Object.is equality[22m

Expected: [32m201[39m
Received: [31m400[39m

  91 | });
  92 | test('UI-09 [FR-10] create text through UI',async({page,request})=>{
> 93 |   await signedIn(page,request);const r=await new TextsPage(page).create('UI reading','Hello world!');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/texts$/);
     |                                                                                                                         ^
  94 | });
  95 | test('UI-10 [FR-16] create card through UI',async({page,request})=>{
  96 |   await signedIn(page,request);const r=await new CardsPage(page).create('hello','привет');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/cards$/);
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:93:121
```

### UI-10 / Chromium

```text
Error: [2mexpect([22m[31mreceived[39m[2m).[22mtoBe[2m([22m[32mexpected[39m[2m) // Object.is equality[22m

Expected: [32m201[39m
Received: [31m404[39m

  94 | });
  95 | test('UI-10 [FR-16] create card through UI',async({page,request})=>{
> 96 |   await signedIn(page,request);const r=await new CardsPage(page).create('hello','привет');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/cards$/);
     |                                                                                                              ^
  97 | });
  98 |
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:96:110
```

### UI-10 / Firefox

```text
Error: [2mexpect([22m[31mreceived[39m[2m).[22mtoBe[2m([22m[32mexpected[39m[2m) // Object.is equality[22m

Expected: [32m201[39m
Received: [31m404[39m

  94 | });
  95 | test('UI-10 [FR-16] create card through UI',async({page,request})=>{
> 96 |   await signedIn(page,request);const r=await new CardsPage(page).create('hello','привет');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/cards$/);
     |                                                                                                              ^
  97 | });
  98 |
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:96:110
```

### UI-10 / WebKit

```text
Error: [2mexpect([22m[31mreceived[39m[2m).[22mtoBe[2m([22m[32mexpected[39m[2m) // Object.is equality[22m

Expected: [32m201[39m
Received: [31m404[39m

  94 | });
  95 | test('UI-10 [FR-16] create card through UI',async({page,request})=>{
> 96 |   await signedIn(page,request);const r=await new CardsPage(page).create('hello','привет');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/cards$/);
     |                                                                                                              ^
  97 | });
  98 |
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:96:110
```

### UI-10 / Mobile-Chromium

```text
Error: [2mexpect([22m[31mreceived[39m[2m).[22mtoBe[2m([22m[32mexpected[39m[2m) // Object.is equality[22m

Expected: [32m201[39m
Received: [31m404[39m

  94 | });
  95 | test('UI-10 [FR-16] create card through UI',async({page,request})=>{
> 96 |   await signedIn(page,request);const r=await new CardsPage(page).create('hello','привет');expect(r.status()).toBe(201);await expect(page).toHaveURL(/\/cards$/);
     |                                                                                                              ^
  97 | });
  98 |
    at D:\Uni\Sem5\ВПО\wordition-api\tests\acceptance\ui\compatibility.spec.cjs:96:110
```

## Дополнительная проверка геометрии и наведения

Фактические computed styles и bounding boxes: [results.json](evidence/visual/results.json). Проверка выполнена отдельно после нагрузочного прогона; явные ожидания, без фиксированных пауз. Скриншоты сделаны с завершением CSS-анимаций для читаемости.

| Браузер | Hover: изменение opacity | Фокус по label | Поля выровнены | Сетка dashboard | Скриншоты |
|---|---|---|---|---|---|
| Chromium | True | True | True | True | [Форма](evidence/visual/Chromium-form.png), [Dashboard](evidence/visual/Chromium-dashboard.png) |
| Firefox | True | True | True | True | [Форма](evidence/visual/Firefox-form.png), [Dashboard](evidence/visual/Firefox-dashboard.png) |
| WebKit | True | True | True | True | [Форма](evidence/visual/WebKit-form.png), [Dashboard](evidence/visual/WebKit-dashboard.png) |
