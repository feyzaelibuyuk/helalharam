// Minimal browser bridge: fixed C# question cards, local voices only, no remote API.
const supported = 'speechSynthesis' in window && 'SpeechSynthesisUtterance' in window;
let current = null;
function status(key) {
    const node = document.querySelector('[data-question-status]');
    if (node) node.textContent = node.dataset[key] || '';
}
function stop() {
    current = null;
    if (supported) window.speechSynthesis.cancel();
}
function voiceFor(language) {
    const matches = window.speechSynthesis.getVoices().filter(
        v => v.lang.toLowerCase().replaceAll('_', '-').split('-')[0] === language
    );
    // Önce cihazdaki çevrimdışı yerel sesi seç; yoksa tarayıcının (Chrome/Edge) ilgili dil sesine geç.
    return matches.find(v => v.localService === true) || matches[0] || null;
}
document.addEventListener('click', event => {
    if (event.target.closest?.('a[href]')) stop();
    const button = event.target.closest?.('[data-question-speak], [data-question-stop]');
    if (!button) return;
    stop();
    if (button.hasAttribute('data-question-stop')) { status('stopped'); return; }
    if (!supported) { status('unsupported'); return; }
    const card = button.closest('[data-question-card]');
    const voice = voiceFor(card.dataset.language);
    if (!voice) { status('voiceMissing'); return; }
    const utterance = new SpeechSynthesisUtterance(card.querySelector('.question-phrase').textContent);
    utterance.lang = voice.lang;
    utterance.voice = voice;
    current = utterance;
    utterance.onend = () => { if (current === utterance) { current = null; status('finished'); } };
    utterance.onerror = () => { if (current === utterance) { current = null; status('failed'); } };
    status('speaking');
    window.speechSynthesis.speak(utterance);
});
if (supported) {
    window.speechSynthesis.getVoices();
    window.speechSynthesis.addEventListener('voiceschanged', () => {
        if (!current && document.querySelector('[data-question-cards]')) status('voicesUpdated');
    });
}
window.addEventListener('pagehide', stop);
window.addEventListener('popstate', stop);
document.addEventListener('submit', stop);
document.addEventListener('visibilitychange', () => { if (document.hidden) stop(); });
