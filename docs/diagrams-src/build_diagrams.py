"""Генерация диаграмм проекта (Graphviz): ER-диаграмма, блок-схемы по ГОСТ 19.701-90, диаграмма прецедентов.
Запуск: python3 build_diagrams.py  (нужны graphviz и pypdf). Результат — в каталоге docs/."""
import os
import subprocess
from pypdf import PdfWriter, PdfReader

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.dirname(HERE)
FONT = "DejaVu Sans"


def render(name, dot, png_dpi=170):
    dot_path = os.path.join(HERE, name + ".dot")
    with open(dot_path, "w", encoding="utf-8") as f:
        f.write(dot)
    subprocess.run(["dot", "-Tpdf", dot_path, "-o", os.path.join(OUT, name + ".pdf")], check=True)
    subprocess.run(["dot", "-Tpng", "-Gdpi=%d" % png_dpi, dot_path, "-o", os.path.join(OUT, name + ".png")], check=True)


# ---------------------------------------------------------------- ER-диаграмма
ENTITIES = {
    "Roles": [("PK", "RoleId"), ("", "RoleName")],
    "Users": [("PK", "UserId"), ("", "Surname"), ("", "FirstName"), ("", "Patronymic"), ("", "Login"), ("", "Password"), ("FK", "RoleId")],
    "Categories": [("PK", "CategoryId"), ("", "CategoryName")],
    "Manufacturers": [("PK", "ManufacturerId"), ("", "ManufacturerName")],
    "Suppliers": [("PK", "SupplierId"), ("", "SupplierName")],
    "Units": [("PK", "UnitId"), ("", "UnitName")],
    "Products": [("PK", "ProductId"), ("", "Article"), ("", "ProductName"), ("FK", "CategoryId"), ("FK", "ManufacturerId"),
                 ("FK", "SupplierId"), ("FK", "UnitId"), ("", "Price"), ("", "DiscountPercent"), ("", "StockQuantity"),
                 ("", "Description"), ("", "ImagePath")],
    "OrderStatuses": [("PK", "StatusId"), ("", "StatusName")],
    "PickupPoints": [("PK", "PickupPointId"), ("", "Address")],
    "Orders": [("PK", "OrderId"), ("", "OrderDate"), ("", "DeliveryDate"), ("FK", "StatusId"), ("FK", "PickupPointId"), ("FK", "UserId")],
    "OrderItems": [("PK, FK", "OrderId"), ("PK, FK", "ProductId"), ("", "Quantity")],
}
RELATIONS = [  # (родитель, потомок) — связь «один ко многим»
    ("Roles", "Users"), ("Categories", "Products"), ("Manufacturers", "Products"), ("Suppliers", "Products"),
    ("Units", "Products"), ("OrderStatuses", "Orders"), ("PickupPoints", "Orders"), ("Users", "Orders"),
    ("Orders", "OrderItems"), ("Products", "OrderItems"),
]


def er_dot():
    lines = ['digraph ER {', 'graph [rankdir=LR, splines=ortho, nodesep=0.5, ranksep=1.3, fontname="%s", pad=0.3];' % FONT,
             'node [shape=plaintext, fontname="%s", fontsize=11];' % FONT, 'edge [dir=both, arrowtail=tee, arrowhead=crow, color="#33475B"];']
    for name, attrs in ENTITIES.items():
        rows = "".join(
            '<TR><TD ALIGN="LEFT" WIDTH="46">%s</TD><TD ALIGN="LEFT">%s</TD></TR>' % ("<B>%s</B>" % key if key else "&#160;", attr) for key, attr in attrs)
        lines.append(
            '%s [label=<<TABLE BORDER="1" CELLBORDER="0" CELLSPACING="0" CELLPADDING="3">'
            '<TR><TD COLSPAN="2" BGCOLOR="#3A6EA5"><FONT COLOR="white"><B>%s</B></FONT></TD></TR>%s</TABLE>>];' % (name, name, rows))
    for parent, child in RELATIONS:
        lines.append("%s -> %s;" % (parent, child))
    lines.append("}")
    return "\n".join(lines)


# ------------------------------------------------- Блок-схемы (ГОСТ 19.701-90)
def terminator(i, text):  # терминатор — скруглённый прямоугольник
    return '%s [shape=box, style="rounded", label="%s"];' % (i, text)


def process(i, text):  # процесс — прямоугольник
    return '%s [shape=box, label="%s"];' % (i, text)


def decision(i, text):  # решение — ромб
    return '%s [shape=diamond, label="%s"];' % (i, text)


def data(i, text):  # данные (ввод/вывод) — параллелограмм
    return '%s [shape=parallelogram, label="%s"];' % (i, text)


def predefined(i, text):  # предопределённый процесс — прямоугольник с двойными боковыми линиями
    return ('%s [shape=plaintext, label=<<TABLE BORDER="0" CELLBORDER="1" CELLSPACING="0" CELLPADDING="4">'
            '<TR><TD WIDTH="10"></TD><TD>%s</TD><TD WIDTH="10"></TD></TR></TABLE>>];' % (i, text.replace("\\n", "<BR/>")))


def storage(i, text):  # запоминающее устройство с прямым доступом
    return '%s [shape=cylinder, label="%s"];' % (i, text)


def loop(i, text):  # подготовка/граница цикла — шестиугольник
    return '%s [shape=hexagon, label="%s"];' % (i, text)


def connector(i, text):  # соединитель — окружность
    return '%s [shape=circle, label="%s", width=0.4, fixedsize=true];' % (i, text)


def edge(a, b, label=None, extra=""):
    attrs = ('label="%s"' % label if label else "") + (", " if label and extra else "") + extra
    return '%s -> %s [%s];' % (a, b, attrs) if attrs else '%s -> %s;' % (a, b)


def chart(title, body):
    head = ['digraph F {', 'graph [rankdir=TB, nodesep=0.5, ranksep=0.42, fontname="%s", labelloc=t, label="%s", fontsize=16, pad=0.3];' % (FONT, title),
            'node [fontname="%s", fontsize=11, margin="0.15,0.08"];' % FONT, 'edge [fontname="%s", fontsize=10];' % FONT]
    return "\n".join(head + body + ["}"])


def flow_main():
    return chart("Блок-схема 1. Запуск приложения, авторизация и основной цикл работы", [
        terminator("start", "Начало"),
        process("open", "Запуск приложения.\\nОткрытие окна входа"),
        data("input", "Ввод логина и пароля\\nлибо выбор «Войти как гость»"),
        decision("isGuest", "Выбран вход\\nгостем?"),
        process("guest", "Роль := «Гость»"),
        process("find", "Поиск пользователя\\nпо логину и паролю"),
        storage("db", "БД\\nBikeShopDb"),
        decision("found", "Пользователь\\nнайден?"),
        data("error", "Сообщение об ошибке:\\nневерный логин или пароль"),
        process("role", "Роль := роль из БД.\\nФИО — в правый верхний угол"),
        predefined("list", "Вывод списка товаров\\n(блок-схема 2)"),
        decision("action", "Действие\\nпользователя?"),
        predefined("orders", "Работа с заказами\\n(блок-схема 4)"),
        predefined("product", "Добавление, изменение, удаление\\nтовара (блок-схема 3)"),
        process("logout", "Сброс пользователя и роли"),
        terminator("end", "Конец"),
        connector("aOut", "А"), connector("aIn", "А"), connector("bOut", "Б"), connector("bIn", "Б"),
        "{rank=same; find; db;}", "{rank=same; start; aIn;}", "{rank=same; list; bIn;}",
        edge("start", "open"), edge("open", "input"), edge("input", "isGuest"),
        edge("isGuest", "guest", "Да"), edge("isGuest", "find", "Нет"),
        edge("find", "db", extra="style=dashed, arrowhead=none, dir=none"),
        edge("find", "found"),
        edge("found", "error", "Нет"), edge("error", "input", extra="constraint=false"),
        edge("found", "role", "Да"),
        edge("guest", "list"), edge("role", "list"),
        edge("list", "action"),
        edge("action", "orders", "«Заказы»\\n(менеджер, админ.)"),
        edge("action", "product", "Товар\\n(администратор)"),
        edge("action", "logout", "«Выход»"),
        edge("action", "end", "Закрытие окна"),
        edge("orders", "bOut"), edge("product", "bOut"), edge("bIn", "list"),
        edge("logout", "aOut"), edge("aIn", "open"),
    ])


def flow_list():
    return chart("Блок-схема 2. Вывод списка товаров, поиск, фильтрация и сортировка", [
        terminator("start", "Начало"),
        process("load", "Чтение товаров из БД\\n(с категорией, производителем,\\nпоставщиком, единицей измерения)"),
        storage("db", "БД\\nBikeShopDb"),
        decision("canFilter", "Роль — менеджер\\nили администратор?"),
        process("search", "Отбор по строке поиска\\n(все текстовые поля)"),
        process("filter", "Отбор по диапазону скидки:\\n0–11,99 / 12–18,99 / 19 и более"),
        process("sort", "Сортировка по количеству,\\nцене или скидке"),
        loop("loopStart", "Для каждого товара\\nв списке"),
        decision("noStock", "Остаток\\n= 0?"),
        process("gray", "Фон строки — серый"),
        decision("bigDiscount", "Скидка\\n> 15%?"),
        process("purple", "Фон строки — #483D8B"),
        decision("hasDiscount", "Скидка\\n> 0?"),
        process("price", "Цена красная перечёркнутая\\n+ итоговая цена чёрная"),
        process("photo", "Фото из ImagePath;\\nесли нет — picture.png"),
        data("show", "Вывод строки\\nна экран"),
        loop("loopEnd", "Конец цикла"),
        decision("changed", "Изменён поиск,\\nфильтр или сортировка?"),
        terminator("end", "Конец"),
        edge("start", "load"), edge("load", "db", extra="style=dashed, arrowhead=none, constraint=false"),
        edge("load", "canFilter"),
        edge("canFilter", "search", "Да"), edge("canFilter", "loopStart", "Нет"),
        edge("search", "filter"), edge("filter", "sort"), edge("sort", "loopStart"),
        edge("loopStart", "noStock"),
        edge("noStock", "gray", "Да"), edge("noStock", "bigDiscount", "Нет"),
        edge("bigDiscount", "purple", "Да"), edge("bigDiscount", "hasDiscount", "Нет"),
        edge("gray", "hasDiscount"), edge("purple", "hasDiscount"),
        edge("hasDiscount", "price", "Да"), edge("hasDiscount", "photo", "Нет"),
        edge("price", "photo"), edge("photo", "show"), edge("show", "loopEnd"),
        edge("loopEnd", "changed"),
        edge("changed", "canFilter", "Да", extra="constraint=false"), edge("changed", "end", "Нет"),
    ])


def flow_product():
    return chart("Блок-схема 3. Добавление, редактирование и удаление товара (администратор)", [
        terminator("start", "Начало"),
        decision("kind", "Выбранная\\nоперация?"),
        decision("isOpen", "Окно редактирования\\nуже открыто?"),
        data("warnOpen", "Предупреждение:\\nзакройте открытое окно"),
        process("openForm", "Открыть форму товара.\\nПри редактировании — загрузить\\nполя из БД, ID только для чтения"),
        data("fill", "Ввод полей формы,\\nвыбор фото"),
        decision("valid", "Данные корректны?\\n(цена ≥ 0, до сотых;\\nколичество ≥ 0; списки выбраны)"),
        data("warnInvalid", "Сообщение с указанием\\nошибки и способа исправления"),
        process("saveImg", "Уменьшить фото до 300×200,\\nсохранить в папку приложения"),
        decision("isNew", "Новый товар?"),
        process("insert", "ID := MAX(ID) + 1.\\nINSERT в БД"),
        process("update", "UPDATE в БД;\\nстарое фото удалить из папки"),
        process("refresh", "Обновить список товаров"),
        decision("inOrder", "Товар есть\\nв заказе?"),
        data("warnDelete", "Предупреждение:\\nудаление невозможно"),
        decision("confirm", "Пользователь\\nподтвердил удаление?"),
        process("delete", "DELETE в БД,\\nудалить файл фото"),
        terminator("end", "Конец"),
        edge("start", "kind"),
        edge("kind", "isOpen", "Добавить /\\nизменить"), edge("kind", "inOrder", "Удалить"),
        edge("isOpen", "warnOpen", "Да"), edge("warnOpen", "end"),
        edge("isOpen", "openForm", "Нет"), edge("openForm", "fill"), edge("fill", "valid"),
        edge("valid", "warnInvalid", "Нет"), edge("warnInvalid", "fill", extra="constraint=false"),
        edge("valid", "saveImg", "Да"), edge("saveImg", "isNew"),
        edge("isNew", "insert", "Да"), edge("isNew", "update", "Нет"),
        edge("insert", "refresh"), edge("update", "refresh"),
        edge("inOrder", "warnDelete", "Да"), edge("warnDelete", "end"),
        edge("inOrder", "confirm", "Нет"),
        edge("confirm", "delete", "Да"), edge("confirm", "end", "Нет"),
        edge("delete", "refresh"), edge("refresh", "end"),
    ])


def flow_orders():
    return chart("Блок-схема 4. Работа с заказами (менеджер, администратор)", [
        terminator("start", "Начало"),
        process("load", "Чтение заказов и их состава из БД"),
        storage("db", "БД\\nBikeShopDb"),
        data("showList", "Вывод списка заказов:\\nартикулы, статус, адрес пункта выдачи,\\nдата заказа, дата выдачи"),
        decision("isAdmin", "Роль —\\nадминистратор?"),
        decision("action", "Действие?"),
        process("form", "Открыть форму заказа\\n(для изменения — загрузить поля)"),
        data("fill", "Ввод: артикулы и количество, статус,\\nадрес пункта выдачи, даты"),
        decision("valid", "Состав не пуст, списки выбраны,\\nдата выдачи ≥ даты заказа?"),
        data("warn", "Сообщение об ошибке\\nи способе исправления"),
        process("save", "INSERT или UPDATE\\nзаказа и его состава"),
        decision("confirm", "Подтвердить\\nудаление заказа?"),
        process("delete", "DELETE заказа\\n(состав удаляется каскадно)"),
        process("refresh", "Обновить список заказов"),
        terminator("end", "Конец (возврат кнопкой «Назад»)"),
        edge("start", "load"), edge("load", "db", extra="style=dashed, arrowhead=none, constraint=false"),
        edge("load", "showList"), edge("showList", "isAdmin"),
        edge("isAdmin", "end", "Нет (только просмотр)"), edge("isAdmin", "action", "Да"),
        edge("action", "form", "Добавить /\\nизменить"), edge("action", "confirm", "Удалить"),
        edge("form", "fill"), edge("fill", "valid"),
        edge("valid", "warn", "Нет"), edge("warn", "fill", extra="constraint=false"),
        edge("valid", "save", "Да"), edge("save", "refresh"),
        edge("confirm", "delete", "Да"), edge("confirm", "end", "Нет"),
        edge("delete", "refresh"), edge("refresh", "end"),
    ])


def usecase_dot():
    lines = ['digraph UC {', 'graph [rankdir=LR, fontname="%s", nodesep=0.35, ranksep=1.0, pad=0.3, splines=true];' % FONT,
             'node [fontname="%s", fontsize=11];' % FONT, 'edge [fontname="%s", fontsize=10];' % FONT]
    actors = {"guest": "Гость", "client": "Авторизированный\\nклиент", "manager": "Менеджер", "admin": "Администратор"}
    for key, label in actors.items():
        lines.append('%s [shape=box, style="filled", fillcolor="#EEF2F7", label="«actor»\\n%s"];' % (key, label))
    lines.append('subgraph cluster_sys { label="Система «Продажа велосипедов»"; style=rounded; color="#3A6EA5"; fontsize=13;')
    cases = {
        "uc_guest": "Войти как гость", "uc_login": "Авторизоваться", "uc_logout": "Выйти из учётной записи",
        "uc_view": "Просмотреть список товаров", "uc_search": "Искать товары", "uc_sort": "Сортировать товары",
        "uc_filter": "Фильтровать по скидке", "uc_orders": "Просмотреть заказы",
        "uc_padd": "Добавить товар", "uc_pedit": "Редактировать товар", "uc_pdel": "Удалить товар",
        "uc_oadd": "Добавить заказ", "uc_oedit": "Редактировать заказ", "uc_odel": "Удалить заказ",
        "uc_check": "Проверить данные формы", "uc_inorder": "Проверить наличие товара в заказах",
    }
    for key, label in cases.items():
        lines.append('%s [shape=ellipse, label="%s"];' % (key, label))
    lines.append("}")
    links = [("guest", "uc_guest"), ("guest", "uc_view"), ("client", "uc_login"), ("client", "uc_logout"),
             ("manager", "uc_search"), ("manager", "uc_sort"), ("manager", "uc_filter"), ("manager", "uc_orders"),
             ("admin", "uc_padd"), ("admin", "uc_pedit"), ("admin", "uc_pdel"),
             ("admin", "uc_oadd"), ("admin", "uc_oedit"), ("admin", "uc_odel")]
    for a, u in links:
        lines.append("%s -> %s [arrowhead=none];" % (a, u))
    # обобщение актёров: клиент — частный случай гостя и т. д. (пустая треугольная стрелка)
    for child, parent in [("client", "guest"), ("manager", "client"), ("admin", "manager")]:
        lines.append('%s -> %s [arrowhead=empty, style=solid, color="#33475B"];' % (child, parent))
    for base, inc in [("uc_padd", "uc_check"), ("uc_pedit", "uc_check"), ("uc_oadd", "uc_check"), ("uc_oedit", "uc_check"),
                      ("uc_pdel", "uc_inorder")]:
        lines.append('%s -> %s [style=dashed, arrowhead=open, label="«include»"];' % (base, inc))
    lines.append("}")
    return "\n".join(lines)


if __name__ == "__main__":
    render("er_diagram", er_dot())
    render("usecase_diagram", usecase_dot())
    charts = [("flowchart_1_main", flow_main()), ("flowchart_2_list", flow_list()),
              ("flowchart_3_product", flow_product()), ("flowchart_4_orders", flow_orders())]
    writer = PdfWriter()
    for name, dot in charts:
        render(name, dot)
        for page in PdfReader(os.path.join(OUT, name + ".pdf")).pages:
            writer.add_page(page)
        os.remove(os.path.join(OUT, name + ".pdf"))  # в PDF остаётся один сводный документ
    with open(os.path.join(OUT, "flowchart_gost19701.pdf"), "wb") as f:
        writer.write(f)
    print("ok")
