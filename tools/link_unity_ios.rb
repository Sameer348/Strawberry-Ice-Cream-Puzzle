#!/usr/bin/env ruby
# Links the exported Unity project (ios/unityLibrary) into the Flutter iOS app,
# doing the manual Xcode steps from flutter_embed_unity's README:
#   1. add unityLibrary/Unity-iPhone.xcodeproj to Runner.xcworkspace
#   2. embed UnityFramework.framework in the Runner target (Embed & Sign)
#   3. move the "Thin Binary" build phase below "Embed Frameworks"
# Safe to run more than once.  Usage: ruby tools/link_unity_ios.rb
require 'xcodeproj'

root = File.expand_path('..', __dir__)
ios = File.join(root, 'ios')
abort 'ios/unityLibrary/Unity-iPhone.xcodeproj not found: export Unity first' unless
  File.directory?(File.join(ios, 'unityLibrary', 'Unity-iPhone.xcodeproj'))

# 1. workspace
ws_path = File.join(ios, 'Runner.xcworkspace', 'contents.xcworkspacedata')
ws = File.read(ws_path)
ref = 'group:unityLibrary/Unity-iPhone.xcodeproj'
unless ws.include?(ref)
  ws.sub!('</Workspace>', "   <FileRef\n      location = \"#{ref}\">\n   </FileRef>\n</Workspace>")
  File.write(ws_path, ws)
  puts 'workspace: added Unity-iPhone.xcodeproj'
end

# 2. embed UnityFramework.framework
project = Xcodeproj::Project.open(File.join(ios, 'Runner.xcodeproj'))
target = project.targets.find { |t| t.name == 'Runner' }
fw = project.files.find { |f| f.path == 'UnityFramework.framework' }
unless fw
  group = project.frameworks_group
  fw = group.new_reference('UnityFramework.framework')
  fw.source_tree = 'BUILT_PRODUCTS_DIR'
  fw.last_known_file_type = 'wrapper.framework'
  fw.include_in_index = '0'
end
unless target.frameworks_build_phase.files_references.include?(fw)
  target.frameworks_build_phase.add_file_reference(fw)
end
embed = target.copy_files_build_phases.find { |p| p.symbol_dst_subfolder_spec == :frameworks }
unless embed
  embed = target.new_copy_files_build_phase('Embed Frameworks')
  embed.symbol_dst_subfolder_spec = :frameworks
end
unless embed.files_references.include?(fw)
  bf = embed.add_file_reference(fw)
  bf.settings = { 'ATTRIBUTES' => %w[CodeSignOnCopy RemoveHeadersOnCopy] }
end

# 3. Thin Binary after Embed Frameworks
thin = target.build_phases.find { |p| p.respond_to?(:name) && p.name == 'Thin Binary' }
if thin
  target.build_phases.delete(thin)
  target.build_phases << thin
end

project.save
puts 'Runner: UnityFramework embedded, Thin Binary moved last'

# 4. Build UnityFramework explicitly before Runner in the shared Runner scheme
#    (implicit dependency detection misses it because the plugin pod vendors a
#    stub UnityFramework.xcframework with the same name).
unity = Xcodeproj::Project.open(File.join(ios, 'unityLibrary', 'Unity-iPhone.xcodeproj'))
uf = unity.targets.find { |t| t.name == 'UnityFramework' }
scheme_path = File.join(ios, 'Runner.xcodeproj', 'xcshareddata', 'xcschemes', 'Runner.xcscheme')
scheme = File.read(scheme_path)
unless scheme.include?(uf.uuid)
  entry = <<~XML.gsub(/^/, '         ')
    <BuildActionEntry
       buildForTesting = "YES"
       buildForRunning = "YES"
       buildForProfiling = "YES"
       buildForArchiving = "YES"
       buildForAnalyzing = "YES">
       <BuildableReference
          BuildableIdentifier = "primary"
          BlueprintIdentifier = "#{uf.uuid}"
          BuildableName = "UnityFramework.framework"
          BlueprintName = "UnityFramework"
          ReferencedContainer = "container:unityLibrary/Unity-iPhone.xcodeproj">
       </BuildableReference>
    </BuildActionEntry>
  XML
  scheme.sub!(/(<BuildActionEntries>\n)/) { "#{$1}#{entry}" }
  scheme.sub!('parallelizeBuildables = "YES"', 'parallelizeBuildables = "NO"')
  File.write(scheme_path, scheme)
  puts 'scheme: UnityFramework builds before Runner'
end
