# Доказательства выполнения 31.10.2026

Источник — новый реальный [tests.trx](tests.trx), связанный с [execution.json](execution.json). Скриншоты сняты браузером Microsoft Edge в headless-режиме с локальных HTML-страниц этого отчёта. Изображения не нарисованы вручную и не имитируют UI приложения. На них видны результаты API/unit/scenario-проверок; реальные HTTP-ответы/ожидания отражены в сообщениях Assert внутри TRX и описаниях TC. Секреты, JWT и refresh в отчёте не отображаются.

Исходные страницы доступны в [HTML-отчёте](report/index.html); исходное покрытие — [coverage.cobertura.xml](coverage.cobertura.xml); сборка — [build.log](build.log). В карточках каждого кейса указаны его метод, все параметры и фактический результат. Для параметризованного TC один Failed делает весь TC неуспешным.

## Общие итоги

![Общий результат 55 TC и 121 варианта](screenshots/summary.png)

## Учётные записи и доступ — TC-01–11, TC-54–55

![Учётные записи](screenshots/auth.png)

## Колоды — TC-12–16

![Колоды](screenshots/decks.png)

## Тексты и импорт — TC-17–26, TC-50–52

![Тексты и импорт](screenshots/texts.png)

## Карточки — TC-27–41

![Карточки и повторения](screenshots/cards.png)

## Перевод — TC-42–45, TC-53

![Перевод](screenshots/translation.png)

## Обработка ошибок — TC-46–47

![Ошибки](screenshots/errors.png)

## Данные — TC-48–49

![Репозитории и данные](screenshots/data.png)
