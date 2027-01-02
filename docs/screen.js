const tv = document.querySelector('.tv');
const label = tv.querySelector('.switch');
tv.addEventListener('click', () => {
  const showMenu = tv.getAttribute('aria-pressed') !== 'true';
  tv.setAttribute('aria-pressed', String(showMenu));
  label.textContent = showMenu ? label.dataset.on : label.dataset.off;
  document.querySelector('.preview figcaption').hidden = !showMenu;
});
