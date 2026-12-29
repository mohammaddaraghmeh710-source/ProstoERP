import { test, expect } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';

const widths = [320, 375, 390, 430, 768, 1024, 1280, 1440, 1920];
for (const [locale, direction] of [['ar', 'rtl'], ['en', 'ltr']]) {
  const route = process.env[`CMS_QA_${locale.toUpperCase()}_PATH`];
  for (const width of widths) {
    test(`${locale} at ${width}px`, async ({ page, baseURL }) => {
      test.skip(!route, 'Provide a localized QA route');
      const target = new URL(route, baseURL);
      expect(target.origin).toBe(new URL(baseURL).origin);
      await page.setViewportSize({ width, height: 900 });
      const response = await page.goto(target.href);
      expect(response.ok()).toBeTruthy();
      expect(new URL(page.url()).pathname).toBe(target.pathname);
      await expect(page.locator('html')).toHaveAttribute('lang', new RegExp(`^${locale}(-|$)`, 'i'));
      await expect(page.locator('html')).toHaveAttribute('dir', direction);
      expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1)).toBeTruthy();
      if ([390, 1440].includes(width)) {
        const results = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa']).analyze();
        expect(results.violations).toEqual([]);
        if (process.env.CMS_QA_VISUAL === '1') await expect(page).toHaveScreenshot(`${locale}-${width}.png`, { animations: 'disabled' });
      }
    });
  }
}
