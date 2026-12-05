(() => {
    'use strict';
    const temporaryDarkPalette = {
        '--mud-palette-primary': '#4CAF82',
        '--mud-palette-primary-text': '#071B12',
        '--mud-palette-secondary': '#9AA5FF',
        '--mud-palette-secondary-text': '#161A36',
        '--mud-palette-info': '#7DA2E6',
        '--mud-palette-info-text': '#0A1A33',
        '--mud-palette-success': '#4CAF82',
        '--mud-palette-success-text': '#071B12',
        '--mud-palette-warning': '#E5A34B',
        '--mud-palette-warning-text': '#271A06',
        '--mud-palette-error': '#EF7F8C',
        '--mud-palette-error-text': '#2A0B10',
        '--mud-palette-text-primary': '#E7ECE8',
        '--mud-palette-text-secondary': '#B4BDB7',
        '--mud-palette-appbar-background': '#18221C',
        '--mud-palette-appbar-text': '#F4F7F5',
        '--mud-palette-background': '#101512',
        '--mud-palette-background-gray': '#151B17',
        '--mud-palette-surface': '#1B211C',
        '--mud-palette-drawer-background': '#171D19',
        '--mud-palette-drawer-text': '#D8DFDA',
        '--mud-palette-drawer-icon': '#AAB4AD',
        '--mud-palette-lines-default': '#354139',
        '--mud-palette-lines-inputs': '#536258',
        '--mud-palette-table-lines': '#354139',
        '--mud-palette-divider': '#354139'
    };
    let themeReference;
    function clearTemporaryPalette() {
        for (const name of Object.keys(temporaryDarkPalette)) document.documentElement.style.removeProperty(name);
    }
    function apply(effective) {
        document.documentElement.dataset.stashTheme = effective;
        document.cookie = 'stash-theme=' + effective + '; Path=/; Max-Age=31536000; SameSite=Lax'
            + (location.protocol === 'https:' ? '; Secure' : '');
        if (effective === 'dark') {
            for (const [name, colour] of Object.entries(temporaryDarkPalette)) document.documentElement.style.setProperty(name, colour);
        } else clearTemporaryPalette();
    }
    document.addEventListener('appearancechange', event => {
        apply(event.detail.effective);
        const reference = themeReference;
        reference?.invokeMethodAsync('AppearanceChanged', event.detail.effective).catch(() => {
            if (themeReference === reference) themeReference = null;
        });
    });
    apply(document.documentElement.dataset.theme);
    window.stashTheme = {
        get: () => document.documentElement.dataset.theme,
        set: value => SelfHostedAppearance.set(value),
        watch(reference) { themeReference = reference; return document.documentElement.dataset.theme; },
        ready: clearTemporaryPalette,
        prefersDark: () => document.documentElement.dataset.theme !== 'light'
    };
})();
