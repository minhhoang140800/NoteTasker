import test from 'node:test';
import assert from 'node:assert/strict';
import {parseTask} from '../dist/schedule.js';

const now = new Date('2026-11-27T10:00:00');

test('time requires an explicit time marker', () => {
  assert.equal(parseTask('Mua 2 hộp sữa', now).Due.slice(11), '09:00:00');
  assert.equal(parseTask('Hẹn 9h30', now).Due.slice(11), '09:30:00');
  assert.equal(parseTask('Hẹn 9 giờ 30', now).Due.slice(11), '09:30:00');
  assert.equal(parseTask('Hẹn 8pm', now).Due.slice(11), '20:00:00');
});

test('RAM and music are not lunar reminders', () => {
  for (const value of ['RAM', 'ram', 'nghe nhạc']) {
    assert.equal(parseTask(value, now).LunarDay, 0, value);
  }
  assert.equal(parseTask('Nhắc rằm', now).LunarDay, 15);
  assert.equal(parseTask('Nhắc ram thang', now).LunarDay, 15);
});

test('fractions followed by quantities are not calendar dates', () => {
  for (const unit of ['kg', 'g', 'ml', 'cm', 'hộp', 'chai', 'cái']) {
    assert.equal(parseTask('Mua 1/2 ' + unit, now).Due.slice(0, 10), '2026-11-28', unit);
  }
});
