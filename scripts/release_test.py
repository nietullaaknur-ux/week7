"""Exercise the published MVC app against a disposable database over HTTPS."""
import csv
import html
import os
import re
import secrets
import shutil
import socket
import sqlite3
import subprocess
import sys
import tempfile
import time
from pathlib import Path
from urllib.parse import urljoin

import requests
from bs4 import BeautifulSoup

root = Path(__file__).resolve().parents[1]
out = root / "artifacts"
out.mkdir(exist_ok=True)
rows = []
def require(condition, message):
    if not condition:
        raise AssertionError(message)

def record(key, title, action):
    try:
        detail = action()
        rows.append((key, title, "PASS", detail or "OK"))
    except Exception as exc:
        rows.append((key, title, "FAIL", str(exc)))
        raise
    finally:
        with (out / "tests.csv").open("w", newline="", encoding="utf-8-sig") as f:
            w = csv.writer(f)
            w.writerow(["ID", "Сценарий", "Нәтиже", "Нақты нәтиже"])
            w.writerows(rows)
        print(*rows[-1], flush=True)

def run_test(directory):
    app = directory / "app"
    shutil.copytree(root / "publish", app)
    db = directory / "smoke.db"
    uploads = directory / "uploads"
    cert, key = directory / "tls.crt", directory / "tls.key"
    subprocess.run(["openssl", "req", "-x509", "-newkey", "rsa:2048", "-nodes",
                    "-days", "1", "-subj", "/CN=localhost", "-addext", "subjectAltName=DNS:localhost",
                    "-keyout", str(key), "-out", str(cert)], check=True, stderr=subprocess.DEVNULL)
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        port = sock.getsockname()[1]
    url = f"https://localhost:{port}"
    admin = "admin@example.test"
    user = "student@example.test"
    password = secrets.token_urlsafe(28) + "Aa1!"
    env = dict(os.environ, ASPNETCORE_ENVIRONMENT="Production", DOTNET_ENVIRONMENT="Production",
               ASPNETCORE_URLS=url, ConnectionStrings__Default=f"Data Source={db}",
               Storage__Uploads=str(uploads), Kestrel__Certificates__Default__Path=str(cert),
               Kestrel__Certificates__Default__KeyPath=str(key))
    exe = ["dotnet", str(app / "Week7.dll")]
    subprocess.run(exe + ["--migrate", "--seed-admin"], cwd=app, env=dict(env, Admin__Email=admin, Admin__Password=password), check=True)
    def session():
        s = requests.Session()
        s.trust_env = False
        s.verify = str(cert)
        return s
    student, manager = session(), session()
    def post(s, form, data, files=None, target=None):
        page = s.get(url + form, timeout=10)
        page.raise_for_status()
        token = BeautifulSoup(page.content, "html.parser").select_one('input[name="__RequestVerificationToken"]')
        require(token is not None, "Missing form token")
        return s.post(url + (target or form), data={**data, "__RequestVerificationToken": token["value"]}, files=files, timeout=20)
    def query(sql, args=()):
        with sqlite3.connect(db) as cx:
            return cx.execute(sql, args).fetchall()
    def ok(resp, code=200):
        require(resp.status_code == code, f"HTTP {resp.status_code}, expected {code}")
    def text(resp):
        return html.unescape(resp.content.decode())
    def smoke():
        for n in range(60):
            try:
                r = student.get(url, timeout=2)
                ok(r)
                require("Login" in r.url and query("select count(*) from Students")[0][0] == 12, "Seed or login missing")
                return "HTTPS 200, Login, 12 students"
            except requests.ConnectionError:
                time.sleep(.4)
        raise AssertionError("Kestrel did not start")
    def register():
        r = post(student, "/Account/Register", dict(FirstName="Test",LastName="Student",Email=user,Password=password,ConfirmPassword=password))
        ok(r)
        require("Login" in r.url and query("select r.Name from AspNetRoles r join AspNetUserRoles ur on ur.RoleId=r.Id join AspNetUsers u on u.Id=ur.UserId where u.Email=?", (user,)) == [("Student",)], "Student role missing")
        return "Student role persisted"
    def login(s, account, pw):
        return post(s,"/Account/Login",dict(Email=account,Password=pw))
    def wrong_login():
        r=login(student,user,password+"x")
        require("Неверный" in text(r) and "Login" in student.get(url).url,"Invalid login accepted")
        return "Login form retained"
    def access():
        ok(login(student,user,password))
        ok(student.get(url+"/Students/Create"),403)
        ok(student.get(url+"/Students/Edit/1"),403)
        return "Create and Edit returned 403"
    fields = dict(FirstName="Smoke",LastName="Demo",Specialty="Test")
    def crud():
        ok(login(manager,admin,password))
        ok(post(manager,"/Students/Create",fields))
        ident=query("select Id from Students where FirstName='Smoke'")[0][0]
        ok(post(manager,f"/Students/Edit/{ident}",dict(fields,FirstName="Edited")))
        require(query("select FirstName from Students where Id=?",(ident,))==[("Edited",)],"Edit not saved")
        return "Created and persisted edit"
    def search():
        for term,count in [(" Алия ",1),("Иванова",1),("Информатика",5)]:
            r=student.get(url+"/Students",params={"searchString":term})
            require(len(BeautifulSoup(r.content,"html.parser").select("tbody tr"))==count,"Unexpected matches")
        return "1, 1, 5 rows on first pages"
    def pages():
        r=student.get(url+"/Students",params={"searchString":"Информатика"})
        soup=BeautifulSoup(r.content,"html.parser")
        link=soup.find("a",string="Далее")
        r=student.get(urljoin(r.url,link["href"]))
        soup2=BeautifulSoup(r.content,"html.parser")
        require(len(soup2.select("tbody tr"))==3 and soup2.select_one("[name=searchString]")["value"]=="Информатика","Filter lost")
        require(not set(tr.get_text() for tr in soup.select("tbody tr")) & set(tr.get_text() for tr in soup2.select("tbody tr")),"Page overlap")
        return "5 + 3 distinct rows, filter retained"
    # Generate a PNG with correct CRCs independently of external image fixtures.
    import struct, zlib
    def chunk(t,d):
        return struct.pack(">I",len(d))+t+d+struct.pack(">I",zlib.crc32(t+d)&0xffffffff)
    png=b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",1,1,8,2,0,0,0))+chunk(b"IDAT",zlib.compress(bytes([0,128,90,10])))+chunk(b"IEND",b"")
    def good_image():
        ok(post(manager,"/Students/Create",dict(fields,FirstName="Avatar"),{"file":("tiny.png",png,"image/png")}))
        ident,path=query("select Id,ProfileImagePath from Students where FirstName='Avatar'")[0]
        require(re.fullmatch(r"uploads/[0-9a-f]{32}\.png",path) is not None,"Bad storage name")
        require("img" in text(student.get(url+f"/Students/Details/{ident}")),"Missing image")
        r=student.get(url+f"/Students/Avatar/{ident}")
        require(r.headers["Content-Type"]=="image/png" and r.content.startswith(png[:8]),"Invalid image response")
        return "GUID name, image/png response"
    def reject(name,data,mime,expected):
        before=query("select count(*) from Students")
        r=post(manager,"/Students/Create",fields,{"file":(name,data,mime)})
        require(expected in text(r) and before==query("select count(*) from Students"),"Validation failed")
        return "Form error, count unchanged"
    def fault():
        # Only the disposable database created by this process is modified.
        with sqlite3.connect(db) as cx: cx.execute("alter table Students rename to TestOfflineStudents")
        try:
            r=student.get(url+"/Students")
            ok(r,500)
            require("Код обращения" in text(r) and "SqliteException" not in text(r),"Detailed error disclosed")
            require("Exception" in (out/"kestrel.log").read_text(errors="replace"),"Exception log missing")
        finally:
            with sqlite3.connect(db) as cx: cx.execute("alter table TestOfflineStudents rename to Students")
        return "HTTP 500, request ID, exception logged"
    def validation():
        before=query("select count(*) from Students")
        post(manager,"/Students/Create",dict(fields,FirstName=""))
        require(before==query("select count(*) from Students"),"Invalid record saved")
        return "Count unchanged"
    def delete():
        ident,path=query("select Id,ProfileImagePath from Students where FirstName='Avatar'")[0]
        ok(post(manager,"/Students",{},target=f"/Students/Delete/{ident}"))
        require(not query("select Id from Students where Id=?",(ident,)) and not (uploads/Path(path).name).exists(),"Orphan remains")
        return "Row and file removed"
    def no_results():
        r=student.get(url+"/Students",params={"searchString":"MissingTerm77","pageNumber":-1})
        require("Студенты не найдены" in text(r),"Missing empty state")
        return "Empty list message"
    with (out/"kestrel.log").open("w",encoding="utf8") as log:
        process=subprocess.Popen(exe,cwd=app,env=env,stdout=log,stderr=subprocess.STDOUT)
        try:
            for row in [
                ("T10","Таза ортада Release",smoke),("T01","Тіркелу",register),("T02","Қате пароль",wrong_login),
                ("T03","Рөлдік шектеу",access),("T04","Қосу және өзгерту",crud),("T05","Іздеу",search),
                ("T06","Бет ауыстыру",pages),("T07","PNG жүктеу",good_image),
                ("T08","Қате кеңейтім",lambda:reject("a.txt",b"text","text/plain","Разрешены")),
                ("T09","Production қатесі",fault),("T11","Міндетті өріс",validation),
                ("T12","Үлкен файл",lambda:reject("a.png",png+bytes(2*1024*1024),"image/png","Размер")),
                ("T13","Бос нәтиже",no_results),("T14","Жазба мен аватарды өшіру",delete),
                ("T15","Қате мазмұн",lambda:reject("a.png",b"text","image/png","обработать"))]:
                record(*row)
        finally:
            process.terminate()
            process.wait(timeout=15)
if __name__=="__main__":
    with tempfile.TemporaryDirectory() as tmp:
        run_test(Path(tmp))
