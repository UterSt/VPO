# Wordition UI

Фронтенд для Wordition API. React + TypeScript + Vite + Tailwind CSS.

## Быстрый старт

```bash
npm install
cp .env.example .env
```

Открой `.env` и укажи URL своего API:
```
VITE_API_URL=http://localhost:5232
```

```bash
npm run dev
```

## Сборка для продакшена

```bash
npm run build
npm run preview
```

## Стек

- **React 18 + TypeScript + Vite**
- **Tailwind CSS v3** + **Radix UI** — стили и компоненты
- **React Router v6** — маршрутизация
- **TanStack Query** — серверный стейт
- **Zustand** — клиентский стейт
- **i18next** — интернационализация (RU / EN)
- **Axios** — HTTP + авто-рефреш JWT
- **Sonner** — уведомления

## Переменные окружения

| Переменная | Описание |
|---|---|
| `VITE_API_URL` | URL бэкенда, например `http://localhost:5232` |
