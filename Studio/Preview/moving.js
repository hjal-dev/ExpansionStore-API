(function () {
    var MOST_FRAMES = 300;
    var BIGGEST_SIDE = 1200;
    var stage = document.getElementById('stage');
    var video = null;
    var frames = [];
    var sourceWidth = 0;
    var sourceHeight = 0;
    var seconds = 0;
    var loaded = false;
    var busy = false;
    var settings = { width: 490, height: 490, start: 0, length: 3, whole: false };

    function send(message) {
        window.chrome.webview.postMessage(message);
    }

    function background(brush, width, height) {
        brush.save();
        brush.translate(width / 2, height / 2);
        brush.scale(width * 0.75, height * 0.85);
        var light = brush.createRadialGradient(0, 0, 0, 0, 0, 1);
        light.addColorStop(0, 'rgb(58,60,56)');
        light.addColorStop(1, 'rgb(16,17,16)');
        brush.fillStyle = light;
        brush.fillRect(-1, -1, 2, 2);
        brush.restore();
    }

    function pictureAt(time) {
        if (video) {
            return video;
        }
        var wanted = time % seconds;
        for (var i = frames.length - 1; i > 0; i--) {
            if (frames[i].from <= wanted + 0.0005) {
                return frames[i].picture;
            }
        }
        return frames[0].picture;
    }

    function draw(canvas, width, height, time) {
        if (canvas.width !== width || canvas.height !== height) {
            canvas.width = width;
            canvas.height = height;
        }
        var brush = canvas.getContext('2d');
        brush.imageSmoothingQuality = 'high';
        background(brush, width, height);
        var across = width / sourceWidth;
        var down = height / sourceHeight;
        var scale = settings.whole ? Math.min(across, down) : Math.max(across, down);
        var drawnWidth = sourceWidth * scale;
        var drawnHeight = sourceHeight * scale;
        brush.drawImage(pictureAt(time), (width - drawnWidth) / 2, (height - drawnHeight) / 2, drawnWidth, drawnHeight);
    }

    function show() {
        requestAnimationFrame(show);
        if (busy || !loaded) {
            return;
        }
        if (video) {
            if (!video.seeking && (video.currentTime < settings.start - 0.1 || video.currentTime >= settings.start + settings.length || video.ended)) {
                video.currentTime = settings.start;
            }
            if (video.paused) {
                video.play().catch(function () {});
            }
        }
        draw(stage, settings.width, settings.height, settings.start + (performance.now() / 1000) % settings.length);
    }

    function seek(time) {
        return new Promise(function (done, failed) {
            var timer = setTimeout(function () { failed(new Error('the video stopped answering')); }, 10000);
            video.addEventListener('seeked', function () {
                clearTimeout(timer);
                done();
            }, { once: true });
            video.currentTime = Math.min(time, Math.max(0, seconds - 0.001));
        });
    }

    async function loadVideo(blob) {
        video = document.createElement('video');
        video.muted = true;
        video.playsInline = true;
        video.preload = 'auto';
        await new Promise(function (done, failed) {
            video.addEventListener('loadeddata', done, { once: true });
            video.addEventListener('error', function () { failed(new Error('this kind of video isn\'t supported')); }, { once: true });
            video.src = URL.createObjectURL(blob);
        });
        sourceWidth = video.videoWidth;
        sourceHeight = video.videoHeight;
        seconds = video.duration;
        if (!sourceWidth || !isFinite(seconds) || seconds <= 0) {
            throw new Error('the length of this video can\'t be read');
        }
    }

    async function loadPicture(blob, mime) {
        var decoder = new ImageDecoder({ data: await blob.arrayBuffer(), type: mime });
        await decoder.completed;
        await decoder.tracks.ready;
        var count = Math.min(decoder.tracks.selectedTrack.frameCount, MOST_FRAMES);
        if (count < 2) {
            throw new Error('this picture doesn\'t move');
        }
        for (var i = 0; i < count; i++) {
            var image = (await decoder.decode({ frameIndex: i })).image;
            var shrink = Math.min(1, BIGGEST_SIDE / Math.max(image.displayWidth, image.displayHeight));
            sourceWidth = Math.round(image.displayWidth * shrink);
            sourceHeight = Math.round(image.displayHeight * shrink);
            var picture = await createImageBitmap(image, { resizeWidth: sourceWidth, resizeHeight: sourceHeight, resizeQuality: 'high' });
            frames.push({ picture: picture, from: seconds });
            seconds += (image.duration || 100000) / 1000000;
            image.close();
        }
        decoder.close();
    }

    async function load(message) {
        try {
            var answer = await fetch('/source');
            if (!answer.ok) {
                throw new Error('the file can\'t be opened');
            }
            var blob = await answer.blob();
            if (message.mime.indexOf('video/') === 0) {
                await loadVideo(new Blob([blob], { type: message.mime }));
            } else {
                await loadPicture(blob, message.mime);
            }
            loaded = true;
            send({ type: 'loaded', seconds: seconds });
        } catch (error) {
            send({ type: 'problem', text: error.message });
        }
    }

    function toText(canvas, mime, quality) {
        return new Promise(function (done, failed) {
            canvas.toBlob(function (blob) {
                if (!blob || blob.type !== mime) {
                    failed(new Error('a picture couldn\'t be written'));
                    return;
                }
                var reader = new FileReader();
                reader.onload = function () { done(reader.result.substring(reader.result.indexOf(',') + 1)); };
                reader.readAsDataURL(blob);
            }, mime, quality);
        });
    }

    async function make(message) {
        busy = true;
        try {
            if (video) {
                video.pause();
            }
            var canvas = document.createElement('canvas');
            for (var i = 0; i < message.frames; i++) {
                var time = settings.start + i * settings.length / message.frames;
                if (video) {
                    await seek(time);
                }
                if (i === 0 && message.stillWidth) {
                    draw(canvas, message.stillWidth, message.stillHeight, time);
                    send({ type: 'still', data: await toText(canvas, 'image/png') });
                }
                draw(canvas, message.width, message.height, time);
                send({ type: 'frame', data: await toText(canvas, 'image/webp', message.quality) });
            }
            send({ type: 'made' });
        } catch (error) {
            send({ type: 'problem', text: error.message });
        }
        busy = false;
    }

    window.chrome.webview.addEventListener('message', function (event) {
        var message = event.data;
        if (message.type === 'load') {
            load(message);
        } else if (message.type === 'settings') {
            settings = message;
        } else if (message.type === 'make') {
            make(message);
        }
    });

    show();
    send({ type: 'ready' });
})();
