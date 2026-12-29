(() => {
  'use strict'
  const home = document.querySelector('.employee-home')
  if (!home) return

  // The master page refreshes these panels via ASP.NET AJAX and live notifications.
  home.querySelectorAll('[data-home-count]').forEach(badge => {
    const panel = document.querySelector('[id$="' + badge.dataset.homeCount + '"]')
    if (!panel) return
    const sync = () => {
      const source = panel.querySelector('.badge')
      const value = source ? source.textContent.trim() : ''
      badge.querySelector('bdi').textContent = value
      badge.hidden = !value
      badge.classList.toggle('is-zero', value === '0')
    }
    sync()
    new MutationObserver(sync).observe(panel, { childList: true, characterData: true, subtree: true })
  })
  if (!window.Swiper) return

  const speed = matchMedia('(prefers-reduced-motion: reduce)').matches ? 0 : 300
  const feature = home.querySelector('[data-home-carousel="feature"]')
  const dots = home.querySelector('.home-dots')
  const banner = new Swiper(feature, { speed, a11y: false, watchOverflow: true, slidesPerView: 1 })

  function updateBanner() {
    Array.from(dots.children).forEach((button, i) => {
      const active = banner.activeIndex === i
      button.setAttribute('aria-pressed', String(active))
      banner.slides[i].setAttribute('aria-hidden', String(!active))
      banner.slides[i].tabIndex = active ? 0 : -1
    })
  }
  Array.from(dots.children).forEach((button, i) => {
    button.addEventListener('click', () => banner.slideTo(i))
  })
  banner.on('slideChange', updateBanner)
  updateBanner()
  feature.classList.add('home-ready')
  feature.addEventListener('keydown', event => {
    if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return
    event.preventDefault()
    const forward = (event.key === 'ArrowLeft') === (getComputedStyle(feature).direction === 'rtl')
    const count = banner.slides.length
    const next = (banner.activeIndex + (forward ? 1 : -1) + count) % count
    banner.slideTo(next)
    banner.slides[next].focus({ preventScroll: true })
  })
  dots.hidden = false
})()
