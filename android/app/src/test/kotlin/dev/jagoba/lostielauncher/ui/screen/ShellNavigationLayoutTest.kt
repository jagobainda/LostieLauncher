package dev.jagoba.lostielauncher.ui.screen

import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import io.kotest.matchers.floats.plusOrMinus
import io.kotest.matchers.floats.shouldBeLessThan
import io.kotest.matchers.shouldBe
import org.junit.jupiter.api.DisplayName
import org.junit.jupiter.api.Test
import org.junit.jupiter.params.ParameterizedTest
import org.junit.jupiter.params.provider.ValueSource

@DisplayName("ShellNavigationLayout")
class ShellNavigationLayoutTest {
    @Test
    fun `FAQ search leaves room for the first result above a landscape keyboard`() {
        collapseFaqTitle(122.dp) shouldBe true
        collapseFaqTitle(340.dp) shouldBe false
    }

    @Test
    fun `a compact width always uses the bottom bar`() {
        shellNavigationLayout(width = 411.dp, availableHeight = 700.dp, itemCount = 6) shouldBe
            ShellNavigationLayout.Bar
    }

    @Test
    fun `a tall medium width keeps the desktop item size and inset`() {
        shellNavigationLayout(width = 800.dp, availableHeight = 1_100.dp, itemCount = 6) shouldBe
            ShellNavigationLayout.Rail(itemHeight = 60.dp, verticalInset = 15.dp)
        shellNavigationLayout(width = 800.dp, availableHeight = 390.dp, itemCount = 6) shouldBe
            ShellNavigationLayout.Rail(itemHeight = 60.dp, verticalInset = 15.dp)
    }

    @Test
    fun `items share the height before the inset gives way`() {
        shellNavigationLayout(width = 914.dp, availableHeight = 330.dp, itemCount = 6) shouldBe
            ShellNavigationLayout.Rail(itemHeight = 50.dp, verticalInset = 15.dp)
    }

    @Test
    fun `phone landscape shrinks the inset instead of an item below the touch target`() {
        shellNavigationLayout(width = 914.dp, availableHeight = 313.dp, itemCount = 6) shouldBe
            ShellNavigationLayout.Rail(itemHeight = 48.dp, verticalInset = 12.5.dp)
        shellNavigationLayout(width = 914.dp, availableHeight = 288.dp, itemCount = 6) shouldBe
            ShellNavigationLayout.Rail(itemHeight = 48.dp, verticalInset = 0.dp)
    }

    @Test
    fun `the bottom bar is the fallback only when six touch targets cannot fit`() {
        shellNavigationLayout(width = 914.dp, availableHeight = 287.dp, itemCount = 6) shouldBe
            ShellNavigationLayout.Bar
    }

    @Test
    fun `the breakpoint itself selects the rail`() {
        shellNavigationLayout(width = 600.dp, availableHeight = 390.dp, itemCount = 6) shouldBe
            ShellNavigationLayout.Rail(itemHeight = 60.dp, verticalInset = 15.dp)
        shellNavigationLayout(width = 599.dp, availableHeight = 390.dp, itemCount = 6) shouldBe
            ShellNavigationLayout.Bar
    }

    @Test
    fun `a phone page switches after the swipe distance as a fraction of its width`() {
        sectionSwipeThreshold(swipeDistance = 80.dp, pageWidth = 381.dp) shouldBe 80f / 381f
    }

    @ParameterizedTest(name = "{0} dp")
    @ValueSource(floats = [100f, 150f, 160f])
    fun `a page narrower than twice the swipe distance keeps the half page threshold`(pageWidth: Float) {
        sectionSwipeThreshold(swipeDistance = 80.dp, pageWidth = pageWidth.dp) shouldBe 0.5f
    }

    @ParameterizedTest(name = "{0} dp")
    @ValueSource(floats = [0f, -1f, Float.NaN])
    fun `an unmeasured page keeps the default half page threshold`(pageWidth: Float) {
        sectionSwipeThreshold(swipeDistance = 80.dp, pageWidth = Dp(pageWidth)) shouldBe 0.5f
    }

    @Test
    fun `a tablet page lowers the fraction but keeps the swipe distance`() {
        val phone = sectionSwipeThreshold(swipeDistance = 80.dp, pageWidth = 381.dp)

        val tablet = sectionSwipeThreshold(swipeDistance = 80.dp, pageWidth = 1_200.dp)

        tablet shouldBeLessThan phone
        tablet * 1_200f shouldBe (80f plusOrMinus 0.001f)
    }
}
