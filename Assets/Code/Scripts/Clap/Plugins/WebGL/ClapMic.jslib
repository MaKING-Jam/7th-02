// 웹 빌드용 마이크. MicrophoneStream.cs에서 사용.
// 최근 소리를 모아 두면 유니티가 매 프레임 가져감.
var ClapMicPlugin = {
  $clapMic: {
    // 0 꺼짐, 1 허용 대기, 2 녹음 중, 3 허용 안 됨, 4 마이크 없음, 5 그 밖의 실패 (MicrophoneStream의 MicState와 같은 순서)
    state: 0,
    inUse: false,       // 게임이 지금 마이크를 쓰는 중인지
    request: 0,         // 마이크를 켤 때마다 바뀌는 번호. 이미 취소한 요청의 뒤늦은 결과 구분용
    context: null,
    stream: null,
    releaseTimer: 0,
    wakeReady: false,

    ring: null,         // 최근 소리. 끝까지 차면 처음부터 덮어씀
    writeAt: 0,
    fresh: 0,           // 유니티가 아직 안 가져간 샘플 개수

    push: function (samples) {
      if (!clapMic.inUse) return;
      var ring = clapMic.ring;
      for (var i = 0; i < samples.length; i++) {
        ring[clapMic.writeAt] = samples[i];
        clapMic.writeAt = (clapMic.writeAt + 1) % ring.length;
      }
      clapMic.fresh += samples.length;
    },

    stopTracks: function (stream) {
      stream.getTracks().forEach(function (track) { track.stop(); });
    },

    // 마이크를 완전히 반납
    release: function (nextState) {
      clapMic.request++;
      clearTimeout(clapMic.releaseTimer);
      if (clapMic.stream) clapMic.stopTracks(clapMic.stream);
      if (clapMic.context) clapMic.context.close();
      clapMic.stream = null;
      clapMic.context = null;
      clapMic.state = nextState;
    },

    // 브라우저가 소리 처리를 멈춰 두면 클릭이나 키 입력 때 다시 켬
    wake: function () {
      if (clapMic.inUse && clapMic.context && clapMic.context.state !== 'running') clapMic.context.resume();
    },

    open: function () {
      var request = ++clapMic.request;
      var context;
      clapMic.state = 1;

      if (!clapMic.wakeReady) {
        clapMic.wakeReady = true;
        window.addEventListener('pointerdown', clapMic.wake, true);
        window.addEventListener('keydown', clapMic.wake, true);
      }

      try {
        context = new (window.AudioContext || window.webkitAudioContext)();
      } catch (error) {
        console.warn('[Clap] 소리 처리 시작 실패', error);
        clapMic.state = 5;
        return;
      }
      clapMic.context = context;
      context.resume();

      // 브라우저의 소리 보정은 박수를 자르거나 세기를 바꾸므로 모두 끔
      navigator.mediaDevices.getUserMedia({
        audio: { echoCancellation: false, noiseSuppression: false, autoGainControl: false }
      }).then(function (stream) {
        if (request !== clapMic.request) { // 기다리는 동안 취소됨
          clapMic.stopTracks(stream);
          return;
        }
        clapMic.stream = stream;
        stream.getAudioTracks()[0].onended = function () { // 마이크가 빠짐
          if (request === clapMic.request) clapMic.release(0);
        };

        // 소리를 512개씩 묶어 보내는 코드. 별도 스레드에서 돌아 게임이 버벅여도 소리가 빠지지 않음
        var code =
          "registerProcessor('clap-mic', class extends AudioWorkletProcessor {" +
          "  constructor() { super(); this.block = new Float32Array(512); this.count = 0; }" +
          "  process(inputs) {" +
          "    const input = inputs[0][0];" +
          "    if (input) for (let i = 0; i < input.length; i++) {" +
          "      this.block[this.count++] = input[i];" +
          "      if (this.count === 512) { this.port.postMessage(this.block.slice()); this.count = 0; }" +
          "    }" +
          "    return true;" +
          "  }" +
          "});";
        var url = URL.createObjectURL(new Blob([code], { type: 'application/javascript' }));

        return context.audioWorklet.addModule(url).then(function () {
          URL.revokeObjectURL(url);
          if (request !== clapMic.request) return;
          var node = new AudioWorkletNode(context, 'clap-mic', { channelCount: 1, channelCountMode: 'explicit' });
          node.port.onmessage = function (event) {
            if (request === clapMic.request) clapMic.push(event.data);
          };
          context.createMediaStreamSource(stream).connect(node);
          node.connect(context.destination); // 연결해야 동작함. 내보내는 소리는 없음
          clapMic.state = 2;
        });
      }).catch(function (error) {
        if (request !== clapMic.request) return;
        console.warn('[Clap] 마이크 켜기 실패', error);
        clapMic.release(error.name === 'NotAllowedError' ? 3 : error.name === 'NotFoundError' ? 4 : 5);
      });
    }
  },

  ClapMic_IsSupported: function () {
    return navigator.mediaDevices && navigator.mediaDevices.getUserMedia && window.AudioWorkletNode ? 1 : 0;
  },

  ClapMic_Start: function (ringLength) {
    clearTimeout(clapMic.releaseTimer);
    if (!clapMic.ring) clapMic.ring = new Float32Array(ringLength);
    clapMic.fresh = 0;
    clapMic.inUse = true;
    if (clapMic.state === 1 || clapMic.state === 2) clapMic.wake(); // 아직 반납 전이면 그대로 이어서 사용
    else clapMic.open();
  },

  // 바로 다시 켤 때(캘리브레이션 → 게임, 씬 이동) 허용 창이 또 뜨지 않도록 10초 뒤에 반납
  ClapMic_Stop: function () {
    clapMic.inUse = false;
    clearTimeout(clapMic.releaseTimer);
    clapMic.releaseTimer = setTimeout(function () { clapMic.release(0); }, 10000);
  },

  ClapMic_GetState: function () {
    if (clapMic.state === 2 && clapMic.context.state !== 'running') return 1;
    return clapMic.state;
  },

  ClapMic_GetSampleRate: function () {
    return clapMic.context ? clapMic.context.sampleRate : 0;
  },

  // 새로 들어온 소리를 buffer 앞에서부터 채우고 개수를 돌려줌. 넘쳐서 버린 개수는 dropped
  ClapMic_Read: function (bufferPtr, droppedPtr) {
    var ring = clapMic.ring;
    var count = Math.min(clapMic.fresh, ring.length);
    var start = clapMic.writeAt - count + ring.length;
    for (var i = 0; i < count; i++) HEAPF32[(bufferPtr >> 2) + i] = ring[(start + i) % ring.length];
    HEAP32[droppedPtr >> 2] = clapMic.fresh - count;
    clapMic.fresh = 0;
    return count;
  }
};

autoAddDeps(ClapMicPlugin, '$clapMic');
mergeInto(LibraryManager.library, ClapMicPlugin);
