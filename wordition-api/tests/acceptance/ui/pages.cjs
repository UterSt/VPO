const { expect } = require('@playwright/test');

class AuthPage {
  constructor(page) { this.page = page; this.login = page.locator('#login'); this.password = page.locator('#password'); }
  async open() { await this.page.goto('/login'); await expect(this.login).toBeVisible(); }
  async signIn(login, password) {
    await this.open(); await this.login.fill(login); await this.password.fill(password);
    await this.page.locator('form button[type=submit]').click();
    await expect(this.page).toHaveURL('http://127.0.0.1:4173/');
    await expect(this.page.locator('h1')).toBeVisible();
  }
  async register(login) {
    await this.page.goto('/register');
    await this.page.locator('#login').fill(login);
    await this.page.locator('#email').fill(login+'@example.test');
    await this.page.locator('#password').fill('UiPassword123!');
    await this.page.locator('form button[type=submit]').click();
    await expect(this.page).toHaveURL(/\/login$/);
  }
}
class TextsPage {
  constructor(page) { this.page = page; this.items = page.locator('div.group.bg-card'); }
  async open() {
    const response = this.page.waitForResponse(r => r.url().includes('/api/v1/texts/all') && r.request().method()==='GET');
    await this.page.goto('/texts'); await response;
    await expect(this.page.locator('h1')).toBeVisible();
  }
  async create(title, text) {
    await this.page.goto('/texts/new');
    await this.page.locator('#title').fill(title);
    await this.page.locator('#content').fill(text);
    const response = this.page.waitForResponse(r => r.url().endsWith('/api/v1/texts') && r.request().method()==='POST');
    await this.page.locator('form button[type=submit]').click();
    return response;
  }
}
class CardsPage {
  constructor(page) { this.page = page; }
  async create(word, translation) {
    await this.page.goto('/cards/new');
    await this.page.locator('#word').fill(word); await this.page.locator('#translation').fill(translation);
    const response = this.page.waitForResponse(r => r.url().endsWith('/api/v1/cards') && r.request().method()==='POST');
    await this.page.locator('form button[type=submit]').click();
    return response;
  }
}
module.exports = { AuthPage, TextsPage, CardsPage };
