using System.Collections.Generic;

namespace ShadowsAccess
{
    /// <summary>
    /// Central localization for the accessibility mod.
    ///
    /// Shadows of New York offers English, French, Portuguese and Russian in its language picker
    /// (<c>TranslationManager.Languages</c>); the mod ships all four and follows the game's current
    /// language via <c>TranslationManager.GetCurrentLanguage()</c>. Spanish is kept as well (carried
    /// over from CoteriesAccess): the game's <c>Language</c> enum and text lookup still handle ES,
    /// so it costs nothing and is ready if the game ever exposes it. Anything else falls back to
    /// English.
    ///
    /// Usage:
    ///   Loc.Get("key")              - get a string
    ///   Loc.Get("key", arg1, arg2)  - get a string with {0}, {1} placeholders
    /// </summary>
    public static class Loc
    {
        #region Fields

        private static bool _initialized = false;
        private static string _currentLang = "en";

        private static readonly Dictionary<string, Dictionary<string, string>> _tables =
            new Dictionary<string, Dictionary<string, string>>
            {
                { "en", new Dictionary<string, string>() },
                { "es", new Dictionary<string, string>() },
                { "fr", new Dictionary<string, string>() },
                { "pt", new Dictionary<string, string>() },
                { "ru", new Dictionary<string, string>() },
            };

        #endregion

        #region Public Methods

        /// <summary>
        /// Initializes localization. Call once at mod startup.
        /// Language detection is null-safe: before the game loads it falls back to English.
        /// </summary>
        public static void Initialize()
        {
            if (_initialized) return;
            InitializeStrings();
            _initialized = true;
            RefreshLanguage();
        }

        /// <summary>
        /// Re-reads the game language. Call once the game's TranslationManager exists and whenever
        /// the player changes language in-game.
        /// </summary>
        public static void RefreshLanguage()
        {
            _currentLang = GetGameLanguage();
        }

        /// <summary>
        /// Gets a localized string. Falls back to English, then to the key itself.
        /// </summary>
        public static string Get(string key)
        {
            if (!_initialized) Initialize();

            if (_tables[_currentLang].TryGetValue(key, out string value))
                return value;

            if (_tables["en"].TryGetValue(key, out string engValue))
                return engValue;

            // Last resort: the key itself (helps during debugging).
            return key;
        }

        /// <summary>
        /// Gets a localized string with {0}, {1}, ... placeholders.
        /// </summary>
        public static string Get(string key, params object[] args)
        {
            string template = Get(key);
            try
            {
                return string.Format(template, args);
            }
            catch
            {
                return template;
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Maps the game's current language to a mod table code.
        /// Null-safe: <c>TranslationManager.Instance</c> is a FindObjectOfType that returns null
        /// before the game loads, in which case we default to English.
        /// </summary>
        private static string GetGameLanguage()
        {
            var tm = TranslationManager.Instance;
            if (tm == null) return "en";

            switch (tm.GetCurrentLanguage())
            {
                case TranslationManager.Language.FR: return "fr";
                case TranslationManager.Language.PT: return "pt";
                case TranslationManager.Language.RU: return "ru";
                case TranslationManager.Language.ES: return "es";
                default: return "en";
            }
        }

        /// <summary>
        /// Adds a string in every supported language.
        /// </summary>
        private static void Add(string key, string en, string es, string fr, string pt, string ru)
        {
            _tables["en"][key] = en;
            _tables["es"][key] = es;
            _tables["fr"][key] = fr;
            _tables["pt"][key] = pt;
            _tables["ru"][key] = ru;
        }

        /// <summary>
        /// All mod translations. Order per entry: English, Spanish, French, Portuguese, Russian.
        /// </summary>
        private static void InitializeStrings()
        {
            // ===== GENERAL =====
            Add("mod_loaded",
                "ShadowsAccess loaded. F1 for help.",
                "ShadowsAccess cargado. F1 para ayuda.",
                "ShadowsAccess chargé. F1 pour l'aide.",
                "ShadowsAccess carregado. F1 para ajuda.",
                "ShadowsAccess загружен. F1 — справка.");

            Add("help_keys",
                "Key bindings: F1 help. F2 repeat focused element. F3 repeat last dialogue line. F12 debug mode. H status: hunger, remaining quests and night. Navigate menus with arrow keys, confirm with Enter, go back with Escape. In the log (L key): your traits come first, then K and I read lines, U first, O last. In the glossary (J key): left and right arrows switch tabs, up and down move through entries, Enter reads an entry.",
                "Atajos: F1 ayuda. F2 repetir elemento enfocado. F3 repetir última línea de diálogo. F12 modo depuración. H estado: ansia, misiones restantes y noche. Navega los menús con las flechas, confirma con Enter, vuelve con Escape. En el registro (tecla L): primero tus rasgos, luego K e I leen líneas, U la primera, O la última. En el glosario (tecla J): flechas izquierda y derecha cambian de pestaña, arriba y abajo recorren las entradas, Enter lee una entrada.",
                "Raccourcis : F1 aide. F2 répéter l'élément sélectionné. F3 répéter la dernière réplique. F12 mode débogage. H état : faim, quêtes restantes et nuit. Naviguez dans les menus avec les flèches, validez avec Entrée, revenez avec Échap. Dans le journal (touche L) : vos traits d'abord, puis K et I lisent les lignes, U la première, O la dernière. Dans le glossaire (touche J) : flèches gauche et droite changent d'onglet, haut et bas parcourent les entrées, Entrée lit une entrée.",
                "Atalhos: F1 ajuda. F2 repetir o elemento em foco. F3 repetir a última fala. F12 modo de depuração. H estado: fome, missões restantes e noite. Navegue nos menus com as setas, confirme com Enter, volte com Esc. No registro (tecla L): primeiro seus traços, depois K e I leem as linhas, U a primeira, O a última. No glossário (tecla J): setas esquerda e direita trocam de aba, cima e baixo percorrem as entradas, Enter lê uma entrada.",
                "Клавиши: F1 справка. F2 повторить выбранный элемент. F3 повторить последнюю реплику. F12 режим отладки. H состояние: голод, оставшиеся задания и ночь. Перемещайтесь по меню стрелками, подтверждайте Enter, возвращайтесь Escape. В журнале (клавиша L): сначала ваши черты, затем K и I читают строки, U первая, O последняя. В глоссарии (клавиша J): стрелки влево и вправо переключают вкладки, вверх и вниз перебирают записи, Enter читает запись.");

            Add("focus_none",
                "Nothing focused.",
                "Nada enfocado.",
                "Rien de sélectionné.",
                "Nada em foco.",
                "Ничего не выбрано.");

            Add("debug_on",
                "Debug mode enabled.",
                "Modo depuración activado.",
                "Mode débogage activé.",
                "Modo de depuração ativado.",
                "Режим отладки включён.");

            Add("debug_off",
                "Debug mode disabled.",
                "Modo depuración desactivado.",
                "Mode débogage désactivé.",
                "Modo de depuração desativado.",
                "Режим отладки выключен.");

            // ===== DIALOGUE =====
            Add("line_pause",
                "Ellipsis.",
                "Puntos suspensivos.",
                "Points de suspension.",
                "Reticências.",
                "Многоточие.");

            Add("unknown_speaker",
                "Unknown",
                "Desconocido",
                "Inconnu",
                "Desconhecido",
                "Неизвестный");

            Add("no_dialogue",
                "No recent dialogue.",
                "No hay diálogo reciente.",
                "Aucun dialogue récent.",
                "Nenhum diálogo recente.",
                "Нет недавних реплик.");

            Add("responding_to",
                "Responding to: {0}.",
                "Respondes a: {0}.",
                "Vous répondez à : {0}.",
                "Respondendo a: {0}.",
                "Ответ на: {0}.");

            Add("choices_available",
                "Choose a response. {0} options. Use arrow keys.",
                "Elige una respuesta. {0} opciones. Usa las flechas.",
                "Choisissez une réponse. {0} options. Utilisez les flèches.",
                "Escolha uma resposta. {0} opções. Use as setas.",
                "Выберите ответ. Вариантов: {0}. Используйте стрелки.");

            // Blocked because current Hunger exceeds the choice's MaxHunger threshold: the game
            // paints it red, shows the hunger icon, and no-ops the click (ResponseButton).
            Add("choice_disabled_hunger",
                "not available, too hungry",
                "no disponible, demasiada hambre",
                "indisponible, faim trop forte",
                "indisponível, fome demais",
                "недоступно, слишком сильный голод");

            // Generic unavailable: the choice's Lua conditions failed, so the menu panel left the
            // button non-interactable (StandardUIMenuPanel sets isClickable = response.enabled).
            Add("choice_disabled",
                "not available",
                "no disponible",
                "indisponible",
                "indisponível",
                "недоступно");

            // ===== TEXT INPUT (name field; only reached if the game shows the name panel) =====
            Add("field_focused",
                "Name field. {0}. Press Enter to edit.",
                "Campo de nombre. {0}. Pulsa Enter para editar.",
                "Champ du nom. {0}. Appuyez sur Entrée pour modifier.",
                "Campo de nome. {0}. Pressione Enter para editar.",
                "Поле имени. {0}. Нажмите Enter, чтобы изменить.");

            Add("editing_start",
                "Editing. Type the name, then press Enter to confirm.",
                "Editando. Escribe el nombre y pulsa Enter para confirmar.",
                "Modification. Tapez le nom, puis appuyez sur Entrée pour valider.",
                "Editando. Digite o nome e pressione Enter para confirmar.",
                "Редактирование. Введите имя и нажмите Enter для подтверждения.");

            Add("field_empty",
                "empty",
                "vacío",
                "vide",
                "vazio",
                "пусто");

            Add("deleted",
                "deleted",
                "borrado",
                "effacé",
                "apagado",
                "удалено");

            Add("input_done",
                "Done. {0}. Press down for Accept.",
                "Listo. {0}. Flecha abajo para Aceptar.",
                "Terminé. {0}. Flèche bas pour Accepter.",
                "Pronto. {0}. Seta para baixo para Aceitar.",
                "Готово. {0}. Стрелка вниз — Принять.");

            Add("field_focused_default",
                "Name field. Default name {0}. Press Enter to edit.",
                "Campo de nombre. Nombre por defecto {0}. Pulsa Enter para editar.",
                "Champ du nom. Nom par défaut {0}. Appuyez sur Entrée pour modifier.",
                "Campo de nome. Nome padrão {0}. Pressione Enter para editar.",
                "Поле имени. Имя по умолчанию {0}. Нажмите Enter, чтобы изменить.");

            Add("field_content",
                "Field: {0}.",
                "Campo: {0}.",
                "Champ : {0}.",
                "Campo: {0}.",
                "Поле: {0}.");

            Add("space", "space", "espacio", "espace", "espaço", "пробел");

            Add("name_default_hint",
                "Press Accept for the default name, {0}, or type your own.",
                "Pulsa Aceptar para el nombre por defecto, {0}, o escribe uno.",
                "Appuyez sur Accepter pour le nom par défaut, {0}, ou tapez le vôtre.",
                "Pressione Aceitar para o nome padrão, {0}, ou digite o seu.",
                "Нажмите «Принять» для имени по умолчанию, {0}, или введите своё.");

            Add("name_default_hint_plain",
                "Press Accept for the default name, or type your own.",
                "Pulsa Aceptar para el nombre por defecto, o escribe uno.",
                "Appuyez sur Accepter pour le nom par défaut, ou tapez le vôtre.",
                "Pressione Aceitar para o nome padrão, ou digite o seu.",
                "Нажмите «Принять» для имени по умолчанию или введите своё.");

            // ===== CONVERSATION LOG (journal, L key) =====
            Add("log_open",
                "Log. {0} lines. Press K and I to read, U for first, O for last.",
                "Registro. {0} líneas. Pulsa K e I para leer, U la primera, O la última.",
                "Journal. {0} lignes. K et I pour lire, U la première, O la dernière.",
                "Registro. {0} linhas. K e I para ler, U a primeira, O a última.",
                "Журнал. Строк: {0}. K и I — чтение, U — первая, O — последняя.");

            Add("log_empty",
                "Log. No conversation lines yet.",
                "Registro. Aún no hay líneas de conversación.",
                "Journal. Aucune ligne de conversation pour l'instant.",
                "Registro. Ainda não há falas.",
                "Журнал. Реплик пока нет.");

            Add("log_closed",
                "Log closed.",
                "Registro cerrado.",
                "Journal fermé.",
                "Registro fechado.",
                "Журнал закрыт.");

            Add("log_start",
                "Start of log.",
                "Principio del registro.",
                "Début du journal.",
                "Início do registro.",
                "Начало журнала.");

            Add("log_end",
                "End of log.",
                "Final del registro.",
                "Fin du journal.",
                "Fim do registro.",
                "Конец журнала.");

            // ===== TRAITS (shown at the top of the log; toast on unlock) =====
            // Fallback header only: the game's localized "Traits" label is read from nameTXT.
            Add("traits_header", "Traits", "Rasgos", "Traits", "Traços", "Черты");

            Add("traits_empty",
                "No traits yet.",
                "Aún no tienes rasgos.",
                "Aucun trait pour l'instant.",
                "Nenhum traço ainda.",
                "Черт пока нет.");

            Add("trait_unlocked",
                "New trait: {0}.",
                "Nuevo rasgo: {0}.",
                "Nouveau trait : {0}.",
                "Novo traço: {0}.",
                "Новая черта: {0}.");

            Add("trait_unlocked_unknown",
                "New trait unlocked. See the log, L key.",
                "Nuevo rasgo desbloqueado. Consulta el registro, tecla L.",
                "Nouveau trait débloqué. Consultez le journal, touche L.",
                "Novo traço desbloqueado. Veja o registro, tecla L.",
                "Открыта новая черта. Смотрите журнал, клавиша L.");

            // ===== GLOSSARY / DICTIONARY (J key) =====
            Add("dict_updated",
                "Dictionary updated: {0}.",
                "Diccionario actualizado: {0}.",
                "Dictionnaire mis à jour : {0}.",
                "Dicionário atualizado: {0}.",
                "Словарь обновлён: {0}.");

            Add("dict_tab_count",
                "{0}. {1} entries.",
                "{0}. {1} entradas.",
                "{0}. {1} entrées.",
                "{0}. {1} entradas.",
                "{0}. Записей: {1}.");

            Add("dict_tab_empty",
                "{0}. Empty.",
                "{0}. Vacía.",
                "{0}. Vide.",
                "{0}. Vazia.",
                "{0}. Пусто.");

            Add("tab_all", "All", "Todas", "Toutes", "Todas", "Все");
            Add("tab_new", "New", "Nuevas", "Nouvelles", "Novas", "Новые");
            Add("tab_unread", "Unread", "No leídas", "Non lues", "Não lidas", "Непрочитанные");

            // ===== QUEST OFFER POPUP (story map) =====
            Add("quest_offer",
                "Quest: {0}. {1}",
                "Misión: {0}. {1}",
                "Quête : {0}. {1}",
                "Missão: {0}. {1}",
                "Задание: {0}. {1}");

            Add("quest_can_start",
                "You can start it. Press Enter to accept.",
                "Puedes empezarla. Pulsa Enter para aceptar.",
                "Vous pouvez la commencer. Appuyez sur Entrée pour accepter.",
                "Você pode começá-la. Pressione Enter para aceitar.",
                "Его можно начать. Нажмите Enter, чтобы принять.");

            Add("quest_no_turn",
                "You cannot start it right now.",
                "No puedes empezarla ahora.",
                "Vous ne pouvez pas la commencer maintenant.",
                "Você não pode começá-la agora.",
                "Сейчас его начать нельзя.");

            Add("quest_demo",
                "Not available in the demo.",
                "No disponible en la demo.",
                "Indisponible dans la démo.",
                "Indisponível na demo.",
                "Недоступно в демоверсии.");

            // ===== SETTINGS MENU =====
            Add("value_on", "on", "activado", "activé", "ativado", "вкл");
            Add("value_off", "off", "desactivado", "désactivé", "desativado", "выкл");

            Add("set_text_size", "Dialogue text size", "Tamaño del texto de diálogo", "Taille du texte des dialogues", "Tamanho do texto do diálogo", "Размер текста диалогов");
            Add("set_typing_speed", "Typing speed", "Velocidad de escritura", "Vitesse d'écriture", "Velocidade de digitação", "Скорость печати");
            Add("set_resolution", "Resolution", "Resolución", "Résolution", "Resolução", "Разрешение");
            Add("set_language", "Language", "Idioma", "Langue", "Idioma", "Язык");
            Add("set_options_center", "Dialogue options in center", "Opciones de diálogo en el centro", "Options de dialogue au centre", "Opções de diálogo no centro", "Варианты ответа по центру");
            Add("set_dynamic_bg", "Dynamic backgrounds", "Fondos dinámicos", "Arrière-plans dynamiques", "Fundos dinâmicos", "Динамические фоны");
            Add("set_fullscreen", "Fullscreen", "Pantalla completa", "Plein écran", "Tela cheia", "Полноэкранный режим");
            Add("set_master_vol", "Master volume", "Volumen general", "Volume général", "Volume geral", "Общая громкость");
            Add("set_music_vol", "Music volume", "Volumen de música", "Volume de la musique", "Volume da música", "Громкость музыки");
            Add("set_sfx_vol", "Sound effects volume", "Volumen de efectos", "Volume des effets", "Volume dos efeitos", "Громкость эффектов");
            Add("set_ambience_vol", "Ambience volume", "Volumen de ambiente", "Volume de l'ambiance", "Volume do ambiente", "Громкость окружения");

            // ===== STATUS READOUT (H key) =====
            Add("status_hunger",
                "Hunger: {0} of {1}.",
                "Ansia: {0} de {1}.",
                "Faim : {0} sur {1}.",
                "Fome: {0} de {1}.",
                "Голод: {0} из {1}.");

            Add("status_hunger_nomax",
                "Hunger: {0}.",
                "Ansia: {0}.",
                "Faim : {0}.",
                "Fome: {0}.",
                "Голод: {0}.");

            Add("status_quests_none",
                "No more quests you can start this night.",
                "No puedes empezar más misiones esta noche.",
                "Plus aucune quête à commencer cette nuit.",
                "Não há mais missões para começar nesta noite.",
                "Этой ночью больше нельзя начать задания.");

            Add("status_quests_one",
                "You can start 1 more quest this night.",
                "Puedes empezar 1 misión más esta noche.",
                "Vous pouvez commencer encore 1 quête cette nuit.",
                "Você pode começar mais 1 missão nesta noite.",
                "Этой ночью можно начать ещё 1 задание.");

            Add("status_quests_many",
                "You can start {0} more quests this night.",
                "Puedes empezar {0} misiones más esta noche.",
                "Vous pouvez commencer encore {0} quêtes cette nuit.",
                "Você pode começar mais {0} missões nesta noite.",
                "Этой ночью можно начать ещё заданий: {0}.");

            Add("status_night",
                "Night {0} of {1}.",
                "Noche {0} de {1}.",
                "Nuit {0} sur {1}.",
                "Noite {0} de {1}.",
                "Ночь {0} из {1}.");

            Add("status_unavailable",
                "Status not available right now.",
                "Estado no disponible ahora.",
                "État indisponible pour l'instant.",
                "Estado indisponível no momento.",
                "Состояние сейчас недоступно.");

            // ===== PAUSE MENU =====
            Add("pause_menu", "Paused.", "Pausa.", "Pause.", "Pausado.", "Пауза.");

            // ===== NIGHT TRANSITION (new night begins) =====
            Add("night_new", "New night.", "Nueva noche.", "Nouvelle nuit.", "Nova noite.", "Новая ночь.");

            Add("night_quests_one",
                "You can start 1 quest tonight.",
                "Puedes empezar 1 misión esta noche.",
                "Vous pouvez commencer 1 quête cette nuit.",
                "Você pode começar 1 missão esta noite.",
                "Этой ночью можно начать 1 задание.");

            Add("night_quests_many",
                "You can start {0} quests tonight.",
                "Puedes empezar {0} misiones esta noche.",
                "Vous pouvez commencer {0} quêtes cette nuit.",
                "Você pode começar {0} missões esta noite.",
                "Этой ночью можно начать заданий: {0}.");

            // ===== MAIN MENU CROSS-PROMO BUTTON (OpenUrlController) =====
            // {0} = game title derived from the button's real Steam store URL slug.
            Add("open_store_game",
                "{0} on Steam. Opens the store page in your browser.",
                "{0} en Steam. Abre la página de la tienda en el navegador.",
                "{0} sur Steam. Ouvre la page du magasin dans votre navigateur.",
                "{0} na Steam. Abre a página da loja no navegador.",
                "{0} в Steam. Открывает страницу магазина в браузере.");

            Add("open_store_generic",
                "Store page. Opens in your browser.",
                "Página de la tienda. Se abre en el navegador.",
                "Page du magasin. S'ouvre dans votre navigateur.",
                "Página da loja. Abre no navegador.",
                "Страница магазина. Открывается в браузере.");

            // ===== CREDITS (reachable from the main menu AND at end of run, so stay neutral) =====
            Add("credits_opened",
                "Credits. Hold Escape for 3 seconds to return to the menu.",
                "Créditos. Mantén Escape 3 segundos para volver al menú.",
                "Crédits. Maintenez Échap 3 secondes pour revenir au menu.",
                "Créditos. Segure Esc por 3 segundos para voltar ao menu.",
                "Титры. Удерживайте Escape 3 секунды, чтобы вернуться в меню.");

            // ===== HANDLER-SPECIFIC =====
            // Add per-feature strings here. Convention: [handler]_[action].
        }

        #endregion
    }
}
