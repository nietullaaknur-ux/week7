# Week7 тест есебі

Нақты HTTP нәтижелері тіркелген GitHub Actions run-ының tests.csv файлы бойынша берілген. Жаңартылған миграцияны бөлу өзгерісі үшін жаңа run орындау керек.

| ID | Бастапқы шарт және қадам | Күтілетін нәтиже | Нақты нәтиже | Мәртебе |
|---|---|---|---|---|
| T01 | Жаңа email. Дұрыс деректермен тіркелу | Identity пайдаланушысы және Student рөлі | Student role persisted | PASS |
| T02 | Тіркелген студент. Қате парольмен кіру | Қате хабарламасы, сессия ашылмайды | Login form retained | PASS |
| T03 | Student кірген. Create және Edit/1 ашу | Екі әрекет те 403 қайтарады | Create and Edit returned 403 | PASS |
| T04 | Admin кірген. Жазба қосып, атын өзгерту | Жаңа аты базада сақталады | Created and persisted edit | PASS |
| T05 | Бастапқы каталог. Алия, Иванова, Информатика іздеу | Алғашқы беттерде 1, 1, 5 жол | 1, 1, 5 rows on first pages | PASS |
| T06 | Информатика сүзгісі. Далее сілтемесін ашу | 5 және 3 бірегей жол, сүзгі сақталады | 5 + 3 distinct rows, filter retained | PASS |
| T07 | Admin, дұрыс PNG. Аватармен студент қосып, профиль ашу | GUID атауы, сурет түрі image/png | GUID name, image/png response | PASS |
| T08 | Admin, TXT. Міндетті өрістерді толтырып TXT жіберу | Форма қатесі, жазба саны өзгермейді | Form error, count unchanged | PASS |
| T09 | Оқшау Production базасы. Сынақ базасының Students кестесін уақытша қайта атау, тізімді ашу | HTTP 500, сұрау коды, exception журналда | HTTP 500, request ID, exception logged | PASS |
| T10 | Жаңа уақытша каталог. Publish көшірмесін жаңа базамен HTTPS арқылы қосу | Кіру беті ашылады, базада 12 студент | HTTPS 200, Login, 12 students | PASS |
| T11 | Admin формасы. Атын бос қалдырып сақтау | Жаңа жазба қосылмайды | Count unchanged | PASS |
| T12 | Admin, үлкен PNG. 2 МБ шегінен асқан файлды жіберу | Өлшем туралы қате, база өзгермейді | Form error, count unchanged | PASS |
| T13 | Student кірген. Жоқ мәнмен іздеу, pageNumber=-1 | Бос нәтиже туралы хабарлама | Empty list message | PASS |
| T14 | Аватары бар студент. Admin арқылы жазбаны өшіру | Жазба және оның суреті өшеді | Row and file removed | PASS |
| T15 | PNG деп аталған мәтін. Мәтінді image/png түрімен жіберу | Декодтау қатесі, жазба қосылмайды | Form error, count unchanged | PASS |
