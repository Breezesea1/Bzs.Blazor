export function connect(canvas, advance) {
    if (!canvas || !advance) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;
    let frame = 0;
    function draw() {
        ctx.fillStyle = '#253E4B';
        ctx.fillRect(0, 0, canvas.width, canvas.height);
        ctx.fillStyle = '#BEDFE8';
        for (let x = -80 + frame * 12; x < canvas.width; x += 80) {
            ctx.fillRect(x, 0, 29, canvas.height);
        }
        canvas.dispatchEvent(new CustomEvent('bzs-optical-frame'));
    }
    draw();
    advance.addEventListener('click', () => {
        frame = (frame + 1) % 7;
        draw();
    });
}
