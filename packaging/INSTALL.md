# ANCAD_Latex2CAD — ручная установка

Поддерживаются AutoCAD 2020–2024 x64 под Windows и .NET Framework 4.8. Плагин устанавливается в профиль текущего пользователя без прав администратора.

1. Закройте AutoCAD. Если в свойствах скачанного ZIP есть флажок **Разблокировать**, установите его перед распаковкой.
2. Распакуйте архив. Откройте через `Win+R` папку `%APPDATA%` и при необходимости создайте в ней папки `Autodesk\ApplicationPlugins`.
3. Скопируйте папку `ANCAD_Latex2CAD.bundle` целиком в `ApplicationPlugins`. Файл `PackageContents.xml` должен находиться по пути `%APPDATA%\Autodesk\ApplicationPlugins\ANCAD_Latex2CAD.bundle\PackageContents.xml`.
4. Запустите AutoCAD, откройте чертёж и выполните `LATEX2CAD` в пространстве модели. AutoCAD загрузит подходящую сборку при запуске.

Если политика безопасности AutoCAD требует доверенной папки, добавьте папку пакета с её подпапками в **Параметры → Файлы → Надёжные папки** (`TRUSTEDPATHS`) и перезапустите AutoCAD. Для включения вложенных папок используйте суффикс `\...`, например `C:\Users\<имя>\AppData\Roaming\Autodesk\ApplicationPlugins\ANCAD_Latex2CAD.bundle\...` для обычного расположения профиля. Параметр `APPAUTOLOAD` должен разрешать загрузку при запуске. [Справка Autodesk по установке пакетов](https://help.autodesk.com/cloudhelp/2024/ENU/AutoCAD-Customization/files/GUID-5E50A846-C80B-4FFD-8DD3-C20B22098008.htm)

Для обновления закройте AutoCAD и замените папку `ANCAD_Latex2CAD.bundle` целиком. Для удаления закройте AutoCAD и удалите эту папку.
