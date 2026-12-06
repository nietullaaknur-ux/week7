# Week7 · Студенттер каталогы

GitHub-қа салынатын адрес: https://github.com/nietullaaknur-ux/Week7

6-аптадағы MVC жобасының қорытынды нұсқасы. Admin студент қосады, қарайды, өңдейді және өшіреді. Student каталогты іздеп, профильдерді қарайды. Сурет қабылдағанда кеңейтім, MIME, өлшем, формат және пиксель саны тексеріледі. Аватарлар жабық бумада сақталады.

## Windows-та іске қосу

.NET 8 SDK, PowerShell, бос жергілікті бума қажет. Visual Studio қолдансаңыз ASP.NET workload орнатып, Week7.csproj ашыңыз. Төмендегі PowerShell командаларын жоба түбірінде орындаңыз. Жаңа бос жергілікті базаға жол көрсетіңіз. База мен аватар бумасын репозиторийден тыс сақтаңыз.

```powershell
$env:ConnectionStrings__Default = Read-Host 'SQLite connection string (Data Source=<толық db жолы>)'
$env:Storage__Uploads = Read-Host 'Аватар бумасының толық жолы'
$env:Admin__Email = Read-Host 'Тест әкімшісінің email адресі'
$secret = Read-Host 'Жаңа әкімші құпиясөзі' -AsSecureString
$env:Admin__Password = [System.Net.NetworkCredential]::new('', $secret).Password
dotnet restore
dotnet run --no-launch-profile -- --migrate --seed-admin
Remove-Item Env:Admin__Password
dotnet dev-certs https --trust
dotnet run --launch-profile Week7
```

Браузерде https://localhost:61487 ашыңыз. Әкімші енгізген email және құпиясөзбен кіреді. Құпиясөзге кемінде 8 таңба, бас және кіші әріп, сан, арнайы таңба қосыңыз. Student аккаунтын «Регистрация» бетінде жасаңыз. Қолданыстағы Student аккаунты автоматты түрде Admin рөліне көтерілмейді. Жоба параметрлерді орта айнымалыларынан оқиды. Әзірлеуде балама ретінде User Secrets ішіне ConnectionStrings:Default, Storage:Uploads, Admin:Email және Admin:Password орнатуға болады.

## Конфигурация және ақауды іздеу

Development ортасында толық exception беті, Production ортасында жалпы хабарлама мен сұрау коды көрсетіледі. Техникалық exception журналға түседі. Production конфигурациясында журнал деңгейлері ғана сақталған. HTTPS redirect → routing → authentication → authorization реті сақталады. Кіру және рөлдер Identity арқылы, SQL сұраныстары EF Core арқылы басқарылады.

Visual Studio-да Edit POST ішіндегі SaveChangesAsync жолына F9 басыңыз. Өзгертілген студентті сақтағанда Watch ішінен id және student.FirstName қарап, F10 арқылы сақтаудан өтіңіз. Қай әдіс шақырғанын Call Stack көрсетеді. F11 өз жобаңыздағы әдіске кіреді. Миграция ақауларының орындалған SQLite журналы docs/sqlite-checks.txt ішінде.

## Release және тексеріс

```shell
dotnet publish -c Release -o ./publish
python -m pip install requests beautifulsoup4
python scripts/release_test.py
```

Сынақ үшін Python 3.10+, PATH ішінде OpenSSL және .NET 8 ASP.NET Core Runtime керек. Скрипт Release файлдарын жеке уақытша каталогқа көшіреді, бос SQLite базасын, уақытша пароль мен TLS сертификатын жасайды. T09 тек уақытша базаның Students кестесін қысқа уақытқа қайта атап, қалпына келтіреді. Бірінші қате сынақты тоқтатады. Орындалған жолдар artifacts/tests.csv ішінде, сервер журналы artifacts/kestrel.log ішінде сақталады.

GitHub Actions → Week7 Release іске қосылғанда осы қадамдар орындалады. Жасыл аяқталған run ішіндегі Week7-publish және Week7-test-evidence архивтерін алыңыз. Нақты GitHub commit ID екінші архивтің commit.txt файлында. Сәтсіз run үшін бірінші FAIL нәтижесін не құрастыру журналын қараңыз. Тапсыруға өз Week7 репозиторийіңіздің мекенжайын және сол run-ның commit ID мәнін беріңіз.

## IIS-ке орналастыру және кері қайтару

1. Серверде IIS пен .NET 8 Hosting Bundle (ANCM) орнатыңыз. Жеке сайт пен No Managed Code Application Pool ашыңыз. TLS сертификатын HTTPS binding-ке қосыңыз. IIS сайтын publish бумасына бағыттаңыз; SDK шығарған web.config бірге баруы тиіс.
2. App Pool identity-ге код бумасына Read & Execute, ал сыртқы SQLite каталогына және Storage__Uploads бумасына Modify рұқсатын беріңіз. Production, ConnectionStrings__Default, Storage__Uploads параметрлерін серверде орнатыңыз. Тұрақты Data Protection кілттеріне IIS профилін дайындаңыз. Құпия мәндер жарияланған репозиторийде сақталмайды.
3. Алдыңғы Release пен конфигурацияның қорғалған көшірмесін сақтаңыз. App Pool-ды тоқтатып, жазу операцияларын аяқтатыңыз. SQLite файлын және бар болса -wal, -shm файлдарын бір жинақ ретінде, сондай-ақ аватар бумасын резервке көшіріңіз. Көшірменің бөлек каталогта ашылатынын тексеріңіз.
4. Жаңа Release бумасында сервер параметрлері берілген қызметтік терминалдан `dotnet Week7.dll --migrate` орындаңыз. Алғашқы әкімші үшін бір рет `dotnet Week7.dll --seed-admin` орындап, құпиясөз айнымалысын алып тастаңыз. Қалыпты веб-процесс миграция орындамайды.
5. Сайтты іске қосып, HTTPS арқылы Login, Student тізімі, іздеу және аватарды тексеріңіз. Көшіру сәтсіз болса, трафикті тоқтатыңыз. Алдыңғы Release, база, аватарлар мен сәйкес конфигурацияны бір нұсқаға қайтарыңыз. Тексерістен соң ғана трафикті ашыңыз.

Нұсқаулықтар: [IIS](https://learn.microsoft.com/aspnet/core/host-and-deploy/iis/), [EF Core миграциялары](https://learn.microsoft.com/ef/core/managing-schemas/migrations/applying).

## Тексеру дәлелдері

[Күтілетін және нақты нәтижелер](docs/test-results.md)  
[Қателердің себептері мен түзетуі](docs/fixes.md)  
[Нақты SQLite журналы](docs/sqlite-checks.txt)  
[Интерфейс скриншоттары](docs/screenshots/README.md)

Миграция Data/DatabaseSetup.cs ішінде жеке қызметтік команда арқылы орындалады. Қалыпты іске қосу схемаға өзгеріс енгізбейді. Бұрыннан қолданылған миграция идентификаторлары сақталған.

## Қорғау материалдары

docs ішінде тест есебі, екі миграция қатесінің журналы, 6 слайд және 6 минуттық демонстрация жоспары бар.


## Тіркелген нақты HTTP нәтижелері

docs/evidence/tests.csv файлында 15 сценарий PASS болып тіркелген.
Осы run commit идентификаторы — dead563ea6bc6d99158c5a68cfbec8a268ef9d43.
docs/evidence/kestrel.log сол орындалудың сервер журналын сақтайды.
Бұл нәтижелер бастапқы тексерілген нұсқаға қатысты. Миграцияны бөлек файлға шығарған осы түзету жүктелген соң Actions-та жаңа run жасаңыз. Жаңа commit идентификаторы сол run-нан алынады.
