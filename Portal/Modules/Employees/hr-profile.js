(() => {
  'use strict'
  const compact = matchMedia('(max-width: 991px)')
  let layout

  function openMenu(open) {
    const trigger = layout.querySelector('.hr-menu-button')
    trigger.hidden = !compact.matches
    trigger.setAttribute('aria-expanded', String(open))
    layout.querySelector('#hr-links').hidden = compact.matches && !open
  }

  function selectSection(moveFocus) {
    const links = Array.from(layout.querySelectorAll('[data-sections]'))
    const hash = location.hash.slice(1)
    const current = links.find(link => link.dataset.sections.split(' ').includes(hash)) || links[0]
    const ids = current.dataset.sections.split(' ')
    for (const link of links) link.removeAttribute('aria-current')
    current.setAttribute('aria-current', 'location')
    for (const panel of layout.querySelectorAll('.hr-panels > .card')) {
      panel.hidden = !ids.includes(panel.id)
    }
    layout.querySelector('.hr-menu-button span').textContent = current.textContent.trim()
    openMenu(false)
    if (moveFocus) {
      const target = document.getElementById(ids.includes(hash) ? hash : ids[0])
      target.querySelector('.card-header').focus({ preventScroll: true })
      target.scrollIntoView({ block: 'start' })
    }
  }

  function initialize() {
    const next = document.querySelector('.hr-profile .hr-layout')
    // Only rebuild after an update to the profile itself, not the master page timers.
    if (!next || next === layout) return
    layout = next
    const trigger = layout.querySelector('.hr-menu-button')
    trigger.addEventListener('click', () => openMenu(trigger.getAttribute('aria-expanded') !== 'true'))
    layout.querySelector('.hr-nav').addEventListener('keydown', event => {
      if (event.key === 'Escape' && compact.matches) {
        openMenu(false)
        trigger.focus()
      }
    })
    layout.querySelector('#hr-links').addEventListener('click', event => {
      const link = event.target.closest('[data-sections]')
      if (!link || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey || event.button) return
      event.preventDefault()
      history.replaceState(history.state, '', link.hash)
      selectSection(true)
    })
    selectSection(false)
  }

  initialize()
  if (layout) {
    compact.addEventListener('change', () => openMenu(false))
    window.addEventListener('hashchange', () => selectSection(true))
    if (window.Sys && Sys.Application) Sys.Application.add_load(initialize)
  }
})()
